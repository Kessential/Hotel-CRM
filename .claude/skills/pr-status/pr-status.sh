#!/usr/bin/env bash
# Read-only data for the pr-status skill (see SKILL.md next to this file).
#
#   pr-status.sh            level 1: every open PR, recent merges, what changed since the last run
#   pr-status.sh pr <n>     level 2: one PR in detail (commits, files and their blame owners, conflicts)
#
# Needs git >= 2.38 (merge-tree --write-tree) and an authenticated gh. On Windows it runs in Git Bash,
# which Claude Code uses for shell commands. It changes nothing on GitHub and nothing in the working tree:
# it only fetches origin and keeps the last snapshot under .git/pr-status/.
set -euo pipefail

INTEGRATION=v2

# Some gh versions print a "hint: ... gh event listen" block on stderr after each call about a PR, which
# floods level 1. Drop only those lines: real errors (not logged in, rate limit) still reach stderr.
gh() {
    command gh "$@" 2> >(grep -v -e '^hint:' -e '^  - ' -e 'gh event listen' >&2)
}
# GitHub login or git user.name -> member (CLAUDE.md, "Người đang dùng phiên").
member() {
    case "$1" in
        Kessential | kessential) echo TV1 ;;
        Munn87 | munn87 | munn8726) echo TV2 ;;
        *) echo "?" ;;
    esac
}

# "clean", or the conflicting files, when merging origin/$2 into origin/$1.
conflicts() {
    local into=$1 from=$2 out
    if ! git rev-parse -q --verify "origin/$into" >/dev/null || ! git rev-parse -q --verify "origin/$from" >/dev/null; then
        echo "unknown (branch missing on origin)"
        return
    fi
    if out=$(git merge-tree --write-tree --name-only "origin/$into" "origin/$from" 2>/dev/null); then
        echo clean
    else
        # First line is the tree id, then the conflicted paths up to the blank line before the messages.
        echo "CONFLICT: $(printf '%s\n' "$out" | sed -n '2,/^$/p' | sed '/^$/d' | paste -sd ' ' -)"
    fi
}

# "ahead A, behind B" of a local branch against its origin copy, or nothing when equal or absent.
drift() {
    local branch=$1 counts
    git rev-parse -q --verify "refs/heads/$branch" >/dev/null || return 0
    git rev-parse -q --verify "origin/$branch" >/dev/null || return 0
    counts=$(git rev-list --left-right --count "$branch...origin/$branch")
    set -- $counts
    if [ "$1" != 0 ] || [ "$2" != 0 ]; then
        echo "local $branch: $1 commit(s) only here, $2 only on origin"
    fi
}

# Review comments attached to a line of the diff (the "Files changed" tab). gh pr view does not return
# them, so they come from the REST API. $2 (optional) keeps only those created after that timestamp, which
# this script wrote itself (2026-...Z), so it is safe inside the jq program.
line_comments() {
    local n=$1 since=${2:-}
    gh api --paginate "repos/{owner}/{repo}/pulls/$n/comments" --jq '"'"$since"'" as $since | .[]
        | select(.created_at > $since)
        | "--- #'"$n"' LINE \(.user.login) \(.path):\(.line // .original_line)"
          + (if .line == null then " (outdated: the line changed after the comment)" else "" end)
          + (if .in_reply_to_id then " (reply)" else "" end)
          + " @ \(.created_at)\n\(.body)\n"'
}

line_comment_count() {
    gh api --paginate "repos/{owner}/{repo}/pulls/$1/comments" --jq 'length' | awk '{ c += $1 } END { print c + 0 }'
}

status() {
    local state_dir last_file since now
    state_dir="$(git rev-parse --git-common-dir)/pr-status"
    last_file="$state_dir/last.tsv"
    mkdir -p "$state_dir"
    since=$(sed -n '1s/^# //p' "$last_file" 2>/dev/null || true)
    now=$(date -u +%Y-%m-%dT%H:%M:%SZ)

    git fetch -q --prune origin
    local me
    me=$(git config user.name || true)
    echo "== run by: ${me:-?} ($(member "${me:-}")), at $now UTC; last run: ${since:-never}"

    # Skipped, like drift(), when there is no local copy of the integration branch to be behind.
    if git rev-parse -q --verify "refs/heads/$INTEGRATION" >/dev/null; then
        local behind
        behind=$(git rev-list --count "$INTEGRATION..origin/$INTEGRATION")
        if [ "$behind" != 0 ]; then echo "== local $INTEGRATION is $behind commit(s) behind origin/$INTEGRATION"; fi
    fi

    # number, author, base, head, head sha, draft, decision, updated, latest review per reviewer ("-" if none:
    # read collapses an empty tab field), comment count, title
    local open
    open=$(gh pr list --state open --limit 50 \
        --json number,title,author,baseRefName,headRefName,headRefOid,isDraft,reviewDecision,updatedAt,latestReviews,comments \
        --jq '.[] | [.number, .author.login, .baseRefName, .headRefName, .headRefOid[0:7], .isDraft,
                     (.reviewDecision // "NONE" | if . == "" then "NONE" else . end), .updatedAt,
                     ([.latestReviews[] | "\(.author.login):\(.state)@\(.submittedAt)"] | join(",") | if . == "" then "-" else . end),
                     (.comments | length), .title] | @tsv')

    echo
    echo "== open PRs (number | author | base <- head | sha | decision | reviews | comments | line comments | conflicts)"
    local heads counts=""
    heads=$(printf '%s\n' "$open" | cut -f1,4)
    while IFS=$'\t' read -r n author base head sha draft decision updated reviews ncomments title; do
        [ -z "$n" ] && continue
        local chain="" parent
        parent=$(printf '%s\n' "$heads" | awk -F'\t' -v b="$base" '$2 == b { print $1 }')
        [ -n "$parent" ] && chain=" (stacked on #$parent)"
        local nline
        nline=$(line_comment_count "$n")
        counts+="$n"$'\t'"$nline"$'\n'
        echo "#$n [$author/$(member "$author")] $base <- $head$chain | $sha | $decision$([ "$draft" = true ] && echo ' DRAFT') | reviews: $reviews | comments: $ncomments | line comments: $nline | updated $updated"
        echo "    $title"
        echo "    vs $base: $(conflicts "$base" "$head")"
        if [ "$base" != "$INTEGRATION" ]; then echo "    vs $INTEGRATION: $(conflicts "$INTEGRATION" "$head")"; fi
        local d
        d=$(drift "$head")
        if [ -n "$d" ]; then echo "    WARNING $d"; fi
    done <<<"$open"

    echo
    echo "== merged or closed in the last 24 hours"
    gh pr list --state closed --limit 30 --json number,title,author,state,mergedAt,closedAt \
        --jq '.[] | select((.closedAt | fromdateiso8601) > (now - 86400))
              | "#\(.number) \(.state) \(.mergedAt // .closedAt) [\(.author.login)] \(.title)"'

    # Snapshot: number, head sha, reviews, comment count, line comment count. Compared with the previous
    # run to list changes.
    local snapshot
    snapshot=$(printf '%s\n' "$open" | awk -F'\t' 'NF { print $1 "\t" $5 "\t" $9 "\t" $10 }' |
        awk -F'\t' -v counts="$counts" 'BEGIN { n = split(counts, rows, "\n"); for (i = 1; i <= n; i++) { split(rows[i], f, "\t"); c[f[1]] = f[2] } }
                                        { print $0 "\t" (($1 in c) ? c[$1] : 0) }')
    if [ -n "$since" ]; then
        echo
        echo "== changes since last run ($since)"
        local prev
        prev=$(sed '1d' "$last_file")
        while IFS=$'\t' read -r n sha reviews ncomments nline; do
            [ -z "$n" ] && continue
            local old
            old=$(printf '%s\n' "$prev" | awk -F'\t' -v n="$n" '$1 == n')
            if [ -z "$old" ]; then
                echo "#$n: new PR"
                continue
            fi
            local oline
            IFS=$'\t' read -r _ osha oreviews ocomments oline <<<"$old"
            if [ "$sha" != "$osha" ]; then echo "#$n: new commits ($osha -> $sha)"; fi
            if [ "$reviews" != "$oreviews" ]; then echo "#$n: new review(s)"; fi
            if [ "$ncomments" != "$ocomments" ]; then echo "#$n: comments $ocomments -> $ncomments"; fi
            # A snapshot from before line comments were counted has no fifth column: nothing to compare.
            if [ -n "${oline:-}" ] && [ "$nline" != "$oline" ]; then echo "#$n: line comments $oline -> $nline"; fi
        done <<<"$snapshot"
        printf '%s\n' "$prev" | while IFS=$'\t' read -r n _; do
            [ -z "$n" ] && continue
            printf '%s\n' "$snapshot" | cut -f1 | grep -qx "$n" || echo "#$n: no longer open"
        done

        echo
        echo "== review and comment texts posted since last run"
        printf '%s\n' "$open" | cut -f1 | while read -r n; do
            [ -z "$n" ] && continue
            # $since is the timestamp this script wrote (2026-...Z), so it is safe inside the jq program.
            gh pr view "$n" --json reviews,comments --jq '"'"$since"'" as $since |
                ([.reviews[] | select(.submittedAt > $since) | {t: .submittedAt, h: "REVIEW \(.author.login) \(.state)", b: .body}]
                 + [.comments[] | select(.createdAt > $since) | {t: .createdAt, h: "COMMENT \(.author.login)", b: .body}])
                | sort_by(.t)[] | "--- #'"$n"' \(.h) @ \(.t)\n\(.b)\n"'
            line_comments "$n" "$since"
        done
    fi
    { echo "# $now"; printf '%s\n' "$snapshot"; } >"$last_file"
}

pr() {
    local n=$1
    git fetch -q --prune origin
    local meta base head author
    meta=$(gh pr view "$n" --json baseRefName,headRefName,author --jq '[.baseRefName, .headRefName, .author.login] | @tsv')
    IFS=$'\t' read -r base head author <<<"$meta"

    echo "== PR #$n by $author ($(member "$author")), $base <- $head"
    gh pr view "$n" --json title,state,isDraft,reviewDecision,mergeable,url,body \
        --jq '"\(.title)\nstate \(.state), draft \(.isDraft), decision \(.reviewDecision | if . == "" then "NONE" else . end), mergeable \(.mergeable)\n\(.url)\n\n-- description --\n\(.body)"'

    echo
    echo "== conflicts"
    echo "vs $base: $(conflicts "$base" "$head")"
    if [ "$base" != "$INTEGRATION" ]; then echo "vs $INTEGRATION: $(conflicts "$INTEGRATION" "$head")"; fi
    local d
    d=$(drift "$head")
    if [ -n "$d" ]; then echo "WARNING $d"; fi

    echo
    echo "== commits (author | headline | flags)"
    gh pr view "$n" --json commits --jq '.commits[] |
        "\(.oid[0:7]) \([.authors[].login // .authors[].name] | join(",")) | \(.messageHeadline)"
        + (if ((.messageBody // "") | test("(?i)co-authored-by|generated with")) then " | FLAG: attribution line in message" else "" end)
        + (if (.messageHeadline | startswith("Merge ")) then " | merge" else "" end)'

    echo
    echo "== files (status | path | +/- | blame owners of the lines on $base before the PR)"
    local range="origin/$base...origin/$head"
    git diff --name-status --find-renames "$range" | while IFS=$'\t' read -r st path newpath; do
        local shown=$path owners=""
        [ -n "${newpath:-}" ] && shown="$path -> $newpath"
        local stat
        stat=$(git diff --numstat "$range" -- "${newpath:-$path}" "$path" | awk '{ a += $1; d += $2 } END { print "+" a "/-" d }')
        case "$st" in
            A*) owners="(new file)" ;;
            *)
                owners=$(git blame --line-porcelain "origin/$base" -- "$path" 2>/dev/null |
                    sed -n 's/^author //p' | sort | uniq -c | sort -rn | awk '{ c = $1; $1 = ""; printf "%s%s:%s", (NR > 1 ? ", " : ""), substr($0, 2), c }')
                ;;
        esac
        echo "$st | $shown | $stat | ${owners:-?}"
    done

    echo
    echo "== reviews and comments so far"
    gh pr view "$n" --json reviews,comments --jq '
        ([.reviews[] | {t: .submittedAt, h: "REVIEW \(.author.login) \(.state)", b: .body}]
         + [.comments[] | {t: .createdAt, h: "COMMENT \(.author.login)", b: .body}])
        | sort_by(.t)[] | "--- \(.h) @ \(.t)\n\(.b)\n"'

    echo
    echo "== line comments on the diff (path:line; \"outdated\" = the line changed since)"
    line_comments "$n"
}

case "${1:-status}" in
    status) status ;;
    pr)
        [ -n "${2:-}" ] || { echo "usage: $0 pr <number>" >&2; exit 2; }
        pr "$2"
        ;;
    *) echo "usage: $0 [status] | pr <number>" >&2; exit 2 ;;
esac
