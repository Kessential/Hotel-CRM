using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Tickets;

namespace HotelCRM.BLL.Factories;

/// <summary>Creates and rebuilds <see cref="ComplaintTicket"/> objects.</summary>
public sealed class ComplaintTicketFactory : TicketFactory
{
    /// <inheritdoc />
    public override string TypeKey => ComplaintTicket.TypeKey;

    /// <inheritdoc />
    public override string DisplayName => "Khiếu nại";

    /// <inheritdoc />
    public override string HandlingDepartmentCode => ComplaintTicket.DepartmentCode;

    /// <inheritdoc />
    public override int BaseSlaHours => ComplaintTicket.SlaHours;

    /// <inheritdoc />
    public override bool RequiresDescription => true;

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
        return new ComplaintTicket(customerId, roomId, title, description, priority, slaProfile, createdById, now);
    }

    /// <inheritdoc />
    public override SupportTicket Restore(TicketSnapshot snapshot)
    {
        return ComplaintTicket.Restore(snapshot);
    }
}
