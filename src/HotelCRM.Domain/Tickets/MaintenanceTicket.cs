using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Domain.Tickets;

/// <summary>
/// A report of something broken in a room ("Sửa chữa"). Handled by Engineering within a base time of
/// 12 hours. Q4: the room is required and must be one the customer is staying in when the ticket is filed.
/// </summary>
public sealed class MaintenanceTicket : SupportTicket
{
    /// <summary>Value of <c>tickets.Type</c> for this class.</summary>
    public const string TypeKey = "Maintenance";

    /// <summary>Code of the department that handles maintenance tickets (Q2): <c>ENG</c> (Engineering).</summary>
    public const string DepartmentCode = "ENG";

    /// <summary>Handling time in hours before the multipliers (Q3); the factory reads it for the SLA preview of frm102.</summary>
    public const int SlaHours = 12;

    /// <summary>Creates a new maintenance ticket; see the base constructor for the creation rules (Q3).</summary>
    /// <param name="roomId">Room that needs repair; required.</param>
    /// <exception cref="ValidationException">The title is empty, or <paramref name="roomId"/> is null.</exception>
    public MaintenanceTicket(
        int customerId,
        int? roomId,
        string title,
        string description,
        TicketPriority requestedPriority,
        CustomerSlaProfile slaProfile,
        int createdById,
        DateTime createdAt)
        : base(customerId, roomId, title, description, requestedPriority, slaProfile, createdById, createdAt)
    {
        if (roomId is null)
        {
            throw new ValidationException("Phiếu sửa chữa phải chọn phòng cần sửa.");
        }
    }

    private MaintenanceTicket(TicketSnapshot snapshot)
        : base(snapshot)
    {
    }

    /// <inheritdoc />
    public override string TypeName => TypeKey;

    /// <summary>12 hours.</summary>
    public override int BaseSlaHours => SlaHours;

    /// <summary><c>ENG</c> (Engineering).</summary>
    public override string HandlingDepartmentCode => DepartmentCode;

    /// <summary>Q4: the room must belong to a checked-in booking of the ticket's customer.</summary>
    /// <param name="roomInActiveStay">Result of <see cref="IStayLookup.IsRoomInActiveStay"/> for <c>CustomerId</c> and <c>RoomId</c>.</param>
    /// <exception cref="BusinessRuleException"><paramref name="roomInActiveStay"/> is false.</exception>
    public override void Validate(bool roomInActiveStay)
    {
        if (!roomInActiveStay)
        {
            throw new BusinessRuleException("Phòng đã chọn không thuộc lượt lưu trú đang ở của khách này.");
        }
    }

    /// <summary>
    /// Rebuilds a maintenance ticket from stored data without running the creation rules. Public because
    /// both the factory (BLL) and the ticket repository (DAL) rebuild tickets.
    /// </summary>
    public static MaintenanceTicket Restore(TicketSnapshot snapshot)
    {
        return new MaintenanceTicket(snapshot);
    }
}
