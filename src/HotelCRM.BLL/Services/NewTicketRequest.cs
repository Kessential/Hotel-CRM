using HotelCRM.Domain.Tickets;

namespace HotelCRM.BLL.Services;

/// <summary>What the employee entered on frm102 (BM1). The page copies its InputModel into this record.</summary>
/// <param name="TypeKey">Chosen kind of ticket, a key of the factory table.</param>
/// <param name="CustomerId">Chosen customer.</param>
/// <param name="RoomId">Chosen room, or null; a maintenance ticket needs one.</param>
/// <param name="Title">Short title.</param>
/// <param name="Description">Details.</param>
/// <param name="Priority">Priority chosen by the employee, before the tier boost (Q3).</param>
public sealed record NewTicketRequest(
    string TypeKey,
    int CustomerId,
    int? RoomId,
    string Title,
    string Description,
    TicketPriority Priority);
