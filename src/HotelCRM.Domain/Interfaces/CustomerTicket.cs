namespace HotelCRM.Domain.Interfaces;

/// <summary>
/// One ticket as the customer profile shows it, returned by <see cref="ITicketQuery.GetCustomerTickets"/>.
/// </summary>
/// <param name="TicketId">Number of the ticket.</param>
/// <param name="TypeName">Vietnamese display name of the ticket type (Khiếu nại, Yêu cầu dịch vụ, Sửa chữa).</param>
/// <param name="Title">Title of the ticket.</param>
/// <param name="StateName">Vietnamese display name of the current state (Mới, Đang xử lý, Đã giải quyết, Đã đóng).</param>
/// <param name="CreatedAt">When the ticket was filed.</param>
public sealed record CustomerTicket(
    int TicketId, string TypeName, string Title, string StateName, DateTime CreatedAt);
