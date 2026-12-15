using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Tickets;

namespace HotelCRM.BLL.Factories;

/// <summary>Creates and rebuilds <see cref="ServiceRequestTicket"/> objects.</summary>
public sealed class ServiceRequestTicketFactory : TicketFactory
{
    /// <inheritdoc />
    public override string TypeKey => ServiceRequestTicket.TypeKey;

    /// <inheritdoc />
    public override string DisplayName => "Yêu cầu dịch vụ";

    /// <inheritdoc />
    public override string HandlingDepartmentCode => ServiceRequestTicket.DepartmentCode;

    /// <inheritdoc />
    public override int BaseSlaHours => ServiceRequestTicket.SlaHours;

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
        return new ServiceRequestTicket(customerId, roomId, title, description, priority, slaProfile, createdById, now);
    }

    /// <inheritdoc />
    public override SupportTicket Restore(TicketSnapshot snapshot)
    {
        return ServiceRequestTicket.Restore(snapshot);
    }
}
