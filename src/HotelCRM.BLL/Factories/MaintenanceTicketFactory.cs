using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Tickets;

namespace HotelCRM.BLL.Factories;

/// <summary>Creates and rebuilds <see cref="MaintenanceTicket"/> objects.</summary>
public sealed class MaintenanceTicketFactory : TicketFactory
{
    /// <inheritdoc />
    public override string TypeKey => MaintenanceTicket.TypeKey;

    /// <inheritdoc />
    public override string DisplayName => "Sửa chữa";

    /// <inheritdoc />
    public override string HandlingDepartmentCode => MaintenanceTicket.DepartmentCode;

    /// <inheritdoc />
    public override int BaseSlaHours => MaintenanceTicket.SlaHours;

    /// <inheritdoc />
    public override bool RequiresRoom => true;

    /// <inheritdoc />
    public override SupportTicket Create(
        int customerId,
        string title,
        string description,
        TicketPriority priority,
        CustomerSlaProfile slaProfile,
        int createdById,
        DateTime now,
        int? roomId)
    {
        return new MaintenanceTicket(customerId, roomId, title, description, priority, slaProfile, createdById, now);
    }

    /// <inheritdoc />
    public override SupportTicket Restore(TicketSnapshot snapshot)
    {
        return MaintenanceTicket.Restore(snapshot);
    }
}
