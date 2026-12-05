using HotelCRM.Domain.Tickets;

namespace HotelCRM.BLL.Services;

/// <summary>
/// The "Hạn SLA dự kiến" card of frm102 (Q3): each step of the deadline the ticket would get if it were filed
/// now. Computed by the same Domain functions the ticket's constructor uses; nothing is stored.
/// </summary>
/// <param name="BaseSlaHours">Handling time of the chosen kind: 24, 8 or 12.</param>
/// <param name="RequestedPriority">Priority chosen on the page.</param>
/// <param name="Priority">Priority after the tier boost; the one that would be stored.</param>
/// <param name="SlaFactor">Factor of the customer's tier.</param>
/// <param name="Hours">Hours from now to the deadline.</param>
/// <param name="DueAt">The deadline.</param>
public sealed record DueAtPreview(
    int BaseSlaHours,
    TicketPriority RequestedPriority,
    TicketPriority Priority,
    double SlaFactor,
    double Hours,
    DateTime DueAt);
