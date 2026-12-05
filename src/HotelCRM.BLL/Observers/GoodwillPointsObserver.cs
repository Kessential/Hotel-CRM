using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Loyalty;

namespace HotelCRM.BLL.Observers;

/// <summary>
/// Q12, flow L2: gives the customer goodwill points when one of their tickets is closed. A ConcreteObserver of
/// <see cref="ITicketObserver"/>: the ticket subsystem calls it without knowing this class. It opens no
/// transaction of its own, so everything it writes is rolled back together with the closing when anything fails.
/// </summary>
public sealed class GoodwillPointsObserver : ITicketObserver
{
    private readonly ICustomerRepository _customers;
    private readonly IPointTransactionRepository _points;

    /// <summary>Creates the observer on the request's repositories.</summary>
    public GoodwillPointsObserver(ICustomerRepository customers, IPointTransactionRepository points)
    {
        _customers = customers;
        _points = points;
    }

    /// <summary>
    /// When the ticket is being closed:
    /// 1. loads the customer, before the new ledger line, so the lifetime points do not count it yet;
    /// 2. writes the goodwill line, with the points the ticket type gives;
    /// 3. lets the customer earn them, which may move the tier up (Q9), and saves the customer.
    /// Any other state change is ignored.
    /// </summary>
    /// <exception cref="BusinessRuleException">No customer has the Id of the ticket.</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public void OnStateChanged(TicketStateChange change)
    {
        if (!change.IsClosing)
        {
            return;
        }

        Customer customer = _customers.FindById(change.CustomerId)
            ?? throw new BusinessRuleException($"Không tìm thấy khách hàng {change.CustomerId}.");
        _points.Add(PointTransaction.ForGoodwill(
            0, customer.Id, change.GoodwillPoints, change.TicketId, change.ChangedAt));
        customer.EarnPoints(change.GoodwillPoints);
        _customers.Update(customer);
    }
}
