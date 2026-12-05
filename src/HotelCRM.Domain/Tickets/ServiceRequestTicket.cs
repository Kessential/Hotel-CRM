using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Domain.Tickets;

/// <summary>
/// A request for a service such as extra towels or a late check-out ("Yêu cầu dịch vụ"). Handled by
/// Housekeeping within a base time of 8 hours. Uses the default goodwill points and the default validation.
/// </summary>
public sealed class ServiceRequestTicket : SupportTicket
{
    /// <summary>Value of <c>tickets.Type</c> for this class.</summary>
    public const string TypeKey = "ServiceRequest";

    /// <summary>Code of the department that handles service requests (Q2): <c>HOUSE</c> (Housekeeping).</summary>
    public const string DepartmentCode = "HOUSE";

    /// <summary>Handling time in hours before the multipliers (Q3); the factory reads it for the SLA preview of frm102.</summary>
    public const int SlaHours = 8;

    /// <summary>Creates a new service request; see the base constructor for the creation rules (Q3).</summary>
    /// <exception cref="ValidationException">The title is empty.</exception>
    public ServiceRequestTicket(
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
    }

    private ServiceRequestTicket(TicketSnapshot snapshot)
        : base(snapshot)
    {
    }

    /// <inheritdoc />
    public override string TypeName => TypeKey;

    /// <summary>8 hours.</summary>
    public override int BaseSlaHours => SlaHours;

    /// <summary><c>HOUSE</c> (Housekeeping).</summary>
    public override string HandlingDepartmentCode => DepartmentCode;

    /// <summary>
    /// Rebuilds a service request from stored data without running the creation rules. Public because both
    /// the factory (BLL) and the ticket repository (DAL) rebuild tickets.
    /// </summary>
    public static ServiceRequestTicket Restore(TicketSnapshot snapshot)
    {
        return new ServiceRequestTicket(snapshot);
    }
}
