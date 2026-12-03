---
name: pr-status
description: Hiện trạng và kiểm tra kỹ pull request của repo Hotel-CRM cho TV1 hoặc TV2. Dùng khi người dùng hỏi "kiểm tra hiện trạng pr", "có PR nào mới không", "PR nào chờ mình", "merge được chưa", "review PR 44", "kiểm tra kỹ PR 44", hoặc tiếng Anh "PR status", "check PRs", "review PR <n>". Mức 1 (mặc định) tóm tắt mọi PR đang mở; mức 2 (có số PR) chạy build, test, kiểm phân công, quy tắc CLAUDE.md và soạn bản nháp review. Chỉ đọc, không merge, push hay đăng gì.
argument-hint: "[số PR]"
---

# pr-status: hiện trạng và kiểm tra PR [TV1]

Hai mức. Không có số PR thì làm **mức 1**; có số PR (`/pr-status 44`, "review PR 44", "kiểm tra kỹ #44") thì làm **mức 2**. Trả lời bằng tiếng Việt.

Dữ liệu lấy bằng script đi kèm (bash, chạy được trong Git Bash trên Windows):

```bash
bash .claude/skills/pr-status/pr-status.sh          # mức 1
bash .claude/skills/pr-status/pr-status.sh pr 44    # mức 2, phần dữ liệu
```

Trên Windows chạy bằng công cụ Bash của Claude Code (Git Bash), không gọi `bash` từ PowerShell: ở đó `bash` có thể là WSL, với `git` và `gh` khác. Cần git ≥ 2.38 (`merge-tree --write-tree`) và `gh` đã đăng nhập.

Script chỉ `git fetch` và đọc GitHub qua `gh`; nó ghi lần chạy trước vào `.git/pr-status/last.tsv` (không nằm trong cây làm việc) để mức 1 báo được "thay đổi từ lần trước".

## Không được làm
- Không merge, push, comment, approve, đổi base hay sửa mô tả PR khi người dùng chưa bảo rõ việc đó cho PR đó. Kết quả mức 2 là **bản nháp**; chỉ đăng khi người dùng bảo.
- Không sửa file của người kia (mục "Phân công" của `CLAUDE.md`). Với PR của người kia chỉ đọc, chạy thử, góp ý.
- Không dùng nhánh local để push khi script báo `WARNING local <nhánh>: … only here`: nhánh local đã lệch, bản trên `origin` mới là bản được review. Muốn sửa PR thì làm trên worktree tách từ `origin/<nhánh>`.

## Mức 1: hiện trạng
1. Chạy script không tham số.
2. Đọc dòng đầu `run by: <tên> (TV1|TV2)`: đó là người đang dùng phiên. "Việc của bạn" và "việc chờ người kia" tính theo người này. Tên `?` thì hỏi người dùng là ai.
3. Báo theo khuôn, bỏ mục nào trống:
   - **Thay đổi từ lần trước**: PR mới, commit mới, review mới, comment mới, PR đã merge/đóng. Tóm tắt nội dung review và comment mới ở phần "review and comment texts" (ý chính, các điểm "cần sửa" và "góp ý"), không chép nguyên văn. Comment gắn vào dòng code (`LINE <người> <file>:<dòng>`) nêu kèm file:dòng; `(reply)` là câu trả lời trong cùng luồng.
   - **Bảng hiện trạng**: PR | tác giả | trạng thái duyệt | xung đột | đang chờ gì. Gom chuỗi PR nối nhau (`stacked on #…`) thành một dòng `#40 → #41 → #42` khi chúng cùng trạng thái.
   - **Việc của bạn**: PR của người kia chờ bạn review; PR của bạn có `CHANGES_REQUESTED`, có comment chưa trả lời, hay xung đột với base; PR của bạn đã duyệt và merge được.
   - **Đang chờ người kia**: review, gỡ xung đột, merge.
   - Cảnh báo: `local v2 is N behind` (gợi ý `git pull --ff-only`), `WARNING local … only here` (nhánh lệch, xem mục "Không được làm").
4. Kết thúc bằng một câu hỏi duy nhất nếu có việc người dùng phải quyết (merge PR nào, review PR nào trước); không có thì thôi.

Cách đọc cột xung đột:
- `vs <base>: CONFLICT` là xung đột thật, tính bằng `git merge-tree`; GitHub hay báo `UNKNOWN` ngay sau khi base đổi nên không tin cột `mergeable` của GitHub.
- PR nối nhau có thêm dòng `vs v2`: xung đột ở đó là việc sẽ gặp khi PR dưới merge và base tự chuyển sang `v2`. Báo trước, chưa cần làm.

## Mức 2: kiểm tra kỹ một PR
1. Chạy `pr-status.sh pr <n>`. Đọc mô tả, commit, danh sách file kèm chủ của các dòng cũ (`blame owners`), và các review/comment trước đó, kể cả comment gắn vào dòng code ở mục "line comments on the diff" (để không nêu lại điều đã được trả lời). Comment `outdated` là dòng đã đổi sau khi comment: mở diff hiện tại xem tác giả đã sửa đúng ý chưa.
2. **Chạy được.** Tạo worktree trong thư mục tạm (scratchpad của phiên nếu có; không dùng `.claude/worktrees/`):
   ```bash
   git worktree add --detach <tmp>/pr<n> origin/<head>
   cd <tmp>/pr<n> && git merge --no-commit --no-ff origin/<base>   # gộp tạm, không commit
   dotnet build HotelCRM.sln     # yêu cầu 0 warning, 0 error
   dotnet test HotelCRM.sln      # yêu cầu xanh 100%; ghi số test
   ```
   Xung đột khi gộp tạm thì ghi lại file xung đột và chạy build/test trên `origin/<head>` không gộp. Xong thì `git worktree remove --force <tmp>/pr<n>`.
3. **Soát theo bảng dưới.** Mỗi dòng cho một trong ba kết quả: đạt, cần sửa (chặn merge), góp ý (không chặn). Chỉ nêu điều có bằng chứng trong diff hoặc kết quả chạy; ghi file:dòng.
4. **Lỗi logic.** PR có thêm hoặc sửa dòng ở `.cs`, `.cshtml`, `.js` thì gọi skill `code-review` mức `medium` với số PR. Chỉ đưa vào bản nháp những phát hiện đã tự kiểm lại trên code. PR chỉ xóa file thì không gọi; thay vào đó tìm chỗ còn nhắc tên lớp bị xóa trong code, chú thích và `docs/` (`grep -rnw <tên lớp> src tests docs CLAUDE.md`), và nêu chỗ nào giờ trỏ tới thứ không còn.
5. **Trang web.** PR đổi trang (`Pages/**`, `wwwroot/js/**`, `site.css`) thì liệt kê trang và thao tác cần bấm thử (thêm, sửa, lỗi ô, quyền theo 4 vai trò). Được tự chạy `dotnet run --project src/HotelCRM.GUI` và thử, nhưng vẫn nêu rõ người review phải tự bấm thử trên trình duyệt.
6. **Soạn bản nháp review** theo khuôn hai người đang dùng, rồi hỏi người dùng có đăng không (approve, request changes hay chỉ comment):
   ```
   **Review PR #<n> (TV1|TV2)**
   Mình đã … (đọc diff commit …, chạy trên worktree riêng): build 0 warning, X/X test xanh.
   ### Kết quả chạy thử        (nếu có bấm thử)
   ### Đồng ý                  (các điểm đạt, mỗi ý một dòng, kết thúc bằng ✅)
   ### Cần sửa trước khi merge (cách thử, kết quả, hậu quả, cách sửa gợi ý)
   ### Góp ý (không chặn merge)
   Approve. / Bạn sửa … thì mình approve.
   ```

### Bảng soát mức 2

| Nhóm | Soát | Căn cứ |
|---|---|---|
| Phân công | Mọi file trong diff thuộc phần của tác giả. File bị sửa hay xóa mà `blame owners` phần lớn là người kia thì nêu ra: có thể đúng (code v1 giao lại) nhưng làm đổi tỷ lệ `git blame`, cần người kia đồng ý. Xem dòng thuộc commit nào: `git blame --line-porcelain origin/<base> -- <file>`, gom theo dòng `summary` (dòng của khung v1 hay commit `git mv` khác với dòng tự viết) | `CLAUDE.md` mục "Phân công", "Git" |
| Ranh giới | Service, Domain của phân hệ này không gọi service, bảng, lớp Domain của phân hệ kia; chỉ đi qua interface ở `Domain/Interfaces`. Đổi chữ ký interface ranh giới cần cả hai duyệt | `CLAUDE.md` "Ranh giới hai phân hệ" |
| Kiến trúc | `GUI → BLL → Domain ← DAL`; PageModel không có SQL hay quy tắc nghiệp vụ; BLL không dùng `HttpContext`; không `switch` theo tên loại; khởi tạo bằng tay ở `Program.cs` | `CLAUDE.md` "Kiến trúc", `.claude/rules/*.md` |
| Quy tắc nghiệp vụ | Service tra cứu, Domain quyết định và ném đúng loại ngoại lệ; "không tìm thấy" là `BusinessRuleException`; DAL bọc `SqliteException` thành `DataAccessException`; không `catch {}` rỗng | `CLAUDE.md`, `rules/domain.md`, `rules/bll.md` |
| Phân quyền | Service gọi `actor.EnsureCan…()` trước khi làm; quyền là hàm đa hình, không `is`/`as` | `CLAUDE.md` |
| CSDL | Mọi SQL có tham số; cột sắp xếp lấy từ danh sách cho phép; lưới và báo cáo dùng JOIN, không N+1; ghi nhiều bảng trong `IUnitOfWork.Execute` | `CLAUDE.md`, `rules/dal.md` |
| Web | Handler bọc `ErrorHandler.Run`; ô nhập gắn InputModel; không `Html.Raw` với dữ liệu người dùng; antiforgery giữ mặc định; chữ giao diện tiếng Việt, tiền `#,##0`, ngày `dd/MM/yyyy` | `CLAUDE.md`, `rules/web.md` |
| Test | Không sửa, xóa hay `Skip` test có sẵn khi chưa hỏi; không đụng test của người kia; giá trị kỳ vọng tính tay; `IClock` cố định; tên `Method_Condition_Expected` | `rules/tests.md` |
| Gói | Không thêm gói NuGet ngoài xUnit, `Microsoft.Data.Sqlite`, `ClosedXML`; thư viện giao diện là file tĩnh trong `wwwroot/lib` | `CLAUDE.md` |
| Tài liệu | `docs/PROGRESS.md` có dòng nhật ký của tác giả, không sửa dòng của người kia; mô tả PR khớp diff (PR ghi "chỉ tài liệu" mà xóa code là lệch) | `CLAUDE.md` "Điều kiện xong một module" |
| Git | Message tiếng Anh, không có dòng `Co-Authored-By` hay quảng cáo công cụ (script gắn `FLAG`); mỗi module một commit; base đúng (`v2` hoặc PR ngay dưới trong chuỗi) | `CLAUDE.md` "Git" |
| Quy ước tên | Tên trang `frm…` theo mục 5.1 của `docs/PLAN.md`; "Phiếu yêu cầu", "Chương trình chăm sóc" trên giao diện | `CLAUDE.md` "Ngôn ngữ và định dạng" |

## Khi người dùng bảo gỡ xung đột PR của chính mình
- Làm trên worktree tách từ `origin/<head>` (không dùng nhánh local nếu nó lệch), `git merge origin/<base>`, gỡ, build, test, commit `Merge origin/<base> into <head>`, push `HEAD:refs/heads/<head>`. Không rebase, không force-push nhánh đã có review.
- Xung đột ở bảng nhật ký `docs/PROGRESS.md` (hay gặp nhất): giữ dòng của cả hai bên, xếp theo ngày; kiểm `git diff origin/<base> -- docs/PROGRESS.md` chỉ còn dòng của tác giả PR.
- Merge một PR trong chuỗi xong thì GitHub tự đổi base của PR trên nó sang `v2`; chạy lại mức 1 để xem xung đột mới trước khi merge tiếp.
