namespace HotelCRM.Domain.Customers;

/// <summary>
/// Contact history of the customers (<c>interactions</c>). Written by hand on frm201 (F5.2.5), at check-out (L3)
/// and by <c>InteractionLogger</c> when a ticket is closed (Q12, L2); rows are never changed or deleted.
/// </summary>
public interface IInteractionRepository
{
    /// <summary>Saves a new interaction and returns the Id SQLite gave it; <see cref="Interaction.Id"/> is ignored.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">
    /// The row could not be written, for example the customer, employee or ticket does not exist.
    /// </exception>
    int Add(Interaction interaction);

    /// <summary>Every interaction of one customer, newest first (tab "Tương tác" of frm201).</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<Interaction> GetByCustomer(int customerId);

    /// <summary>True when the customer has at least one interaction, which keeps them from being deleted (Q13).</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    bool HasAnyForCustomer(int customerId);
}
