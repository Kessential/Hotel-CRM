using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Domain.Tickets;

/// <summary>
/// A complaint about the stay ("Khiếu nại"). Handled by Guest Relations within a base time of 24 hours;
/// must describe what happened; closing it gives the customer 50 goodwill points instead of 10.
/// </summary>
public sealed class ComplaintTicket : SupportTicket
{
    /// <summary>Value of <c>tickets.Type</c> for this class.</summary>
    public const string TypeKey = "Complaint";

    /// <summary>Code of the department that handles complaints (Q2): <c>GUEST</c> (Guest Relations).</summary>
    public const string DepartmentCode = "GUEST";

    /// <summary>Handling time in hours before the multipliers (Q3); the factory reads it for the SLA preview of frm102.</summary>
    public const int SlaHours = 24;

    /// <summary>Creates a new complaint; see the base constructor for the creation rules (Q3).</summary>
    /// <exception cref="ValidationException">The title is empty.</exception>
    public ComplaintTicket(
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

    private ComplaintTicket(TicketSnapshot snapshot)
        : base(snapshot)
    {
    }

    /// <inheritdoc />
    public override string TypeName => TypeKey;

    /// <summary>24 hours.</summary>
    public override int BaseSlaHours => SlaHours;

    /// <summary><c>GUEST</c> (Guest Relations).</summary>
    public override string HandlingDepartmentCode => DepartmentCode;

    /// <summary>50 points.</summary>
    public override int GoodwillPoints => 50;

    /// <summary>Q3: a complaint must describe what happened. The room is optional and not checked.</summary>
    /// <param name="roomInActiveStay">Not used by this kind of ticket.</param>
    /// <exception cref="ValidationException">The description is empty.</exception>
    public override void Validate(bool roomInActiveStay)
    {
        if (Description.Length == 0)
        {
            throw new ValidationException("Phiếu khiếu nại phải mô tả sự việc.");
        }
    }

    /// <summary>
    /// Rebuilds a complaint from stored data without running the creation rules. Public because both the
    /// factory (BLL) and the ticket repository (DAL) rebuild tickets.
    /// </summary>
    public static ComplaintTicket Restore(TicketSnapshot snapshot)
    {
        return new ComplaintTicket(snapshot);
    }
}
