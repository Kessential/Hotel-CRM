using HotelCRM.Domain.Common;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Tickets;

namespace HotelCRM.BLL.Factories;

/// <summary>
/// Creator of the Factory Method pattern: each subclass creates and rebuilds one kind of ticket.
/// <c>Program.cs</c> builds one table <see cref="TypeKey"/> → factory; the ticket service (create), the
/// ticket repository (rebuild from <c>tickets.Type</c>) and the type list of frm102 all read that table,
/// so none of them names a concrete ticket class or switches on the type. Adding a kind of ticket is one
/// ticket class, one factory and one line in <c>Program.cs</c>.
/// </summary>
public abstract class TicketFactory
{
    /// <summary>Value of <c>tickets.Type</c> for the tickets this factory makes; the key of the table.</summary>
    public abstract string TypeKey { get; }

    /// <summary>Name of the kind shown to users: Khiếu nại, Yêu cầu dịch vụ, Sửa chữa.</summary>
    public abstract string DisplayName { get; }

    /// <summary>
    /// Code of the department that handles this kind, the same as the ticket's
    /// <see cref="SupportTicket.HandlingDepartmentCode"/>; frm101 lists the kinds each department handles from it.
    /// </summary>
    public abstract string HandlingDepartmentCode { get; }

    /// <summary>
    /// Handling time in hours before the multipliers (Q3), the same constant as the ticket's
    /// <see cref="SupportTicket.BaseSlaHours"/>: frm102 previews the deadline before any ticket exists.
    /// </summary>
    public abstract int BaseSlaHours { get; }

    /// <summary>
    /// Whether this kind needs a description, the rule the ticket's constructor checks: frm102 marks the field
    /// "(bắt buộc)" and says it next to the field before anything is sent. A new kind overrides it if needed.
    /// </summary>
    public virtual bool RequiresDescription => false;

    /// <summary>Whether this kind needs a room, the same way as <see cref="RequiresDescription"/>.</summary>
    public virtual bool RequiresRoom => false;

    /// <summary>Creates a new ticket of this kind: Open, unassigned, with boosted priority and due time (Q3).</summary>
    /// <param name="customerId">Customer the ticket belongs to.</param>
    /// <param name="title">Short title; required.</param>
    /// <param name="description">Details; required for a complaint (checked by <see cref="SupportTicket.Validate"/>).</param>
    /// <param name="priority">Priority chosen by the employee, before the tier boost.</param>
    /// <param name="slaProfile">SLA figures of the customer's tier, from <see cref="ICustomerDirectory.GetSlaProfile"/>.</param>
    /// <param name="createdById">Employee who files the ticket.</param>
    /// <param name="now">Creation time.</param>
    /// <param name="roomId">Room the ticket is about; required for a maintenance ticket, optional otherwise.</param>
    /// <exception cref="ValidationException">Empty title, or no room for a maintenance ticket.</exception>
    public abstract SupportTicket Create(
        int customerId,
        string title,
        string description,
        TicketPriority priority,
        CustomerSlaProfile slaProfile,
        int createdById,
        DateTime now,
        int? roomId);

    /// <summary>Rebuilds a stored ticket of this kind without running the creation rules.</summary>
    /// <param name="snapshot">One row of <c>tickets</c>.</param>
    public abstract SupportTicket Restore(TicketSnapshot snapshot);

    /// <summary>Finds the factory registered for a ticket type.</summary>
    /// <param name="factories">The table built in <c>Program.cs</c>.</param>
    /// <param name="typeKey">Type chosen on the page or read from <c>tickets.Type</c>.</param>
    /// <exception cref="BusinessRuleException">
    /// No factory is registered for <paramref name="typeKey"/> (a request sent by hand, or an unknown type in the
    /// database). The type key is English and is not put in the message.
    /// </exception>
    public static TicketFactory Find(IReadOnlyDictionary<string, TicketFactory> factories, string typeKey)
    {
        if (factories.TryGetValue(typeKey, out TicketFactory? factory))
        {
            return factory;
        }

        throw new BusinessRuleException("Không tìm thấy loại phiếu yêu cầu đã chọn.");
    }
}
