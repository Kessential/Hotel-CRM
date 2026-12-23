using HotelCRM.Domain.Tickets;
using HotelCRM.Domain.Tickets.States;
using HotelCRM.GUI.Ui;

namespace HotelCRM.GUI.Tickets;

/// <summary>
/// The labels of the ticket pages (frm101, frm103, frm104; frm001 and frm105 later): ticket state, priority, SLA
/// deadline and the customer's tier as a <see cref="StatusBadge"/> of the shared component (task 7.10: each
/// subsystem maps its own values to a colour). Display only: whether a ticket is late is decided by
/// <see cref="SupportTicket.IsOverdue"/>, this class only words it.
/// </summary>
public static class TicketBadges
{
    // An active ticket closer than this to its deadline turns amber (09-giao-dien.md 3.5: "khi dưới 4 giờ").
    private static readonly TimeSpan SoonThreshold = TimeSpan.FromHours(4);

    // Keyed by the stored state name; the four states are fixed (task 7.5), not an extension point.
    private static readonly IReadOnlyDictionary<string, Tone> StateTones = new Dictionary<string, Tone>
    {
        [OpenState.StateName] = Tone.Info,
        [InProgressState.StateName] = Tone.Warning,
        [ResolvedState.StateName] = Tone.Success,
        [ClosedState.StateName] = Tone.Neutral,
    };

    // Only a decoration of the choice on frm102: a kind that is not listed gets the plain ticket.
    private static readonly IReadOnlyDictionary<string, string> TypeIcons = new Dictionary<string, string>
    {
        ["Complaint"] = "chat-left-dots",
        ["Maintenance"] = "tools",
        ["ServiceRequest"] = "bell",
    };

    /// <summary>Bootstrap icon of a kind of ticket, by its key.</summary>
    public static string TypeIcon(string typeKey)
    {
        return TypeIcons.GetValueOrDefault(typeKey, "ticket-perforated");
    }

    /// <summary>Every priority, lowest first, for the filter and the form of frm102.</summary>
    public static IReadOnlyList<TicketPriority> Priorities { get; } = Enum.GetValues<TicketPriority>();

    /// <summary>Badge of a state: Mới (blue), Đang xử lý (amber), Đã giải quyết (green), Đã đóng (grey).</summary>
    public static StatusBadge State(TicketState state)
    {
        return new StatusBadge(state.DisplayName, StateTones.GetValueOrDefault(state.Name, Tone.Neutral));
    }

    /// <summary>Vietnamese name of a priority: Thấp, Trung bình, Cao, Khẩn.</summary>
    public static string PriorityName(TicketPriority priority)
    {
        return priority switch
        {
            TicketPriority.Low => "Thấp",
            TicketPriority.Medium => "Trung bình",
            TicketPriority.High => "Cao",
            _ => "Khẩn",
        };
    }

    /// <summary>Name of a log action as BM2 writes it: Lập phiếu, Phân công, Bắt đầu, Giải quyết, Đóng, Mở lại.</summary>
    public static string ActionName(TicketAction action)
    {
        return action switch
        {
            TicketAction.Create => "Lập phiếu",
            TicketAction.Assign => "Phân công",
            TicketAction.Start => "Bắt đầu",
            TicketAction.Resolve => "Giải quyết",
            TicketAction.Close => "Đóng",
            _ => "Mở lại",
        };
    }

    /// <summary>Badge of a priority: Thấp grey, Trung bình blue, Cao amber, Khẩn red.</summary>
    public static StatusBadge Priority(TicketPriority priority)
    {
        Tone tone = priority switch
        {
            TicketPriority.Low => Tone.Neutral,
            TicketPriority.Medium => Tone.Info,
            TicketPriority.High => Tone.Warning,
            _ => Tone.Danger,
        };
        return new StatusBadge(PriorityName(priority), tone);
    }

    /// <summary>
    /// Badge of the SLA deadline (09-giao-dien.md 3.5, Q3). An unfinished ticket: "Còn 3 giờ" (amber under 4
    /// hours) or "Quá hạn 2 giờ" (red). A resolved or closed ticket: "Đạt SLA" (green) or "Trễ 2 giờ 4 phút" (red),
    /// judged by its last resolution.
    /// </summary>
    /// <param name="ticket">The ticket.</param>
    /// <param name="now">Time the page was loaded (<c>IClock</c>).</param>
    public static StatusBadge Sla(SupportTicket ticket, DateTime now)
    {
        bool late = ticket.IsOverdue(now);
        if (!ticket.State.IsActive)
        {
            // A finished ticket always has ResolvedAt (CHECK on tickets.ResolvedAt).
            return late
                ? new StatusBadge($"Trễ {Duration(ticket.ResolvedAt!.Value - ticket.DueAt)}", Tone.Danger)
                : new StatusBadge("Đạt SLA", Tone.Success);
        }

        return Due(ticket.DueAt, now, late);
    }

    /// <summary>
    /// Badge of an unfinished ticket's deadline: "Còn 3 giờ" (amber under 4 hours) or "Quá hạn 2 giờ" (red). For
    /// lists that only carry the deadline (frm101), so they read like the ticket pages.
    /// </summary>
    /// <param name="dueAt">SLA deadline.</param>
    /// <param name="now">Time the page was loaded (<c>IClock</c>).</param>
    /// <param name="overdue">Whether the ticket is late, as <see cref="SupportTicket.IsOverdue"/> decided it.</param>
    public static StatusBadge Due(DateTime dueAt, DateTime now, bool overdue)
    {
        if (overdue)
        {
            return new StatusBadge($"Quá hạn {Duration(now - dueAt)}", Tone.Danger);
        }

        TimeSpan left = dueAt - now;
        return new StatusBadge($"Còn {Duration(left)}", left < SoonThreshold ? Tone.Warning : Tone.Neutral);
    }

    /// <summary>Badge of the customer's tier, by the name the customer subsystem gives.</summary>
    public static StatusBadge Tier(string tierName)
    {
        return new StatusBadge(tierName, Tone.Accent);
    }

    /// <summary>
    /// A length of time in words, at most two units: "2 ngày 3 giờ", "2 giờ 4 phút", "40 phút". Under one minute
    /// reads "1 phút", so a ticket just past its deadline never shows "0 phút".
    /// </summary>
    public static string Duration(TimeSpan span)
    {
        int minutes = Math.Max(1, (int)Math.Ceiling(span.TotalMinutes));
        int days = minutes / (24 * 60);
        int hours = minutes / 60 % 24;
        int rest = minutes % 60;
        if (days > 0)
        {
            return hours > 0 ? $"{days} ngày {hours} giờ" : $"{days} ngày";
        }

        if (hours > 0)
        {
            return rest > 0 ? $"{hours} giờ {rest} phút" : $"{hours} giờ";
        }

        return $"{rest} phút";
    }
}
