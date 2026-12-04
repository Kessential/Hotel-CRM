using HotelCRM.Domain.Campaigns;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Loyalty;
using HotelCRM.Domain.Paging;
using HotelCRM.Domain.Staff;

namespace HotelCRM.BLL.Services;

/// <summary>
/// UC07, F5.1 and F5.2: customer records and the 360 profile (frm201). Every role may read; the methods that
/// write check the permission on their first line (Q6), then look up and write inside one transaction, so no
/// other request can slip in between a check and the write that depends on it.
/// </summary>
public sealed class CustomerService
{
    private readonly ICustomerRepository _customers;
    private readonly IBookingRepository _bookings;
    private readonly ICampaignRepository _campaigns;
    private readonly IInteractionRepository _interactions;
    private readonly IPointTransactionRepository _points;
    private readonly ITicketQuery _tickets;
    private readonly IEmployeeDirectory _employees;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    /// <summary>Creates the service on the request's repositories and unit of work.</summary>
    /// <param name="tickets">Questions about tickets, answered by the ticket subsystem (L5).</param>
    /// <param name="employees">Employee names, answered by the ticket subsystem.</param>
    public CustomerService(
        ICustomerRepository customers,
        IBookingRepository bookings,
        ICampaignRepository campaigns,
        IInteractionRepository interactions,
        IPointTransactionRepository points,
        ITicketQuery tickets,
        IEmployeeDirectory employees,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _customers = customers;
        _bookings = bookings;
        _campaigns = campaigns;
        _interactions = interactions;
        _points = points;
        _tickets = tickets;
        _employees = employees;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    /// <summary>frm201, customer grid: one page of the customers that match <paramref name="filter"/>.</summary>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public PagedResult<CustomerRow> Search(CustomerFilter filter, PageRequest page)
    {
        return _customers.SearchPage(filter, page);
    }

    /// <summary>
    /// frm201, detail page (F5.2):
    /// 1. finds the customer;
    /// 2. reads the interactions and asks for the names of their employees, once for the whole list;
    /// 3. reads the bookings and the point ledger with its balance;
    /// 4. asks the ticket subsystem for the customer's tickets.
    /// </summary>
    /// <exception cref="BusinessRuleException">No customer has this Id.</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public CustomerProfile GetProfile(int customerId)
    {
        Customer customer = FindCustomer(customerId);
        IReadOnlyList<Interaction> interactions = _interactions.GetByCustomer(customerId);

        List<int> employeeIds = interactions.Select(i => i.EmployeeId).OfType<int>().Distinct().ToList();
        IReadOnlyDictionary<int, string> names = _employees.GetNames(employeeIds);
        List<CustomerInteractionRow> rows = interactions
            .Select(i => new CustomerInteractionRow(
                i, i.EmployeeId is { } id ? names.GetValueOrDefault(id) : null))
            .ToList();

        return new CustomerProfile(
            customer,
            _bookings.GetByCustomer(customerId),
            rows,
            _points.GetLedger(customerId),
            _points.GetBalance(customerId),
            _tickets.GetCustomerTickets(customerId));
    }

    /// <summary>
    /// F5.1, new customer (BM4):
    /// 1. <c>actor.EnsureCanEditCustomers()</c>;
    /// 2. builds the customer, which checks the fields (Q7);
    /// 3. looks up which values another customer already uses and lets the customer refuse them (Q7);
    /// 4. saves it.
    /// </summary>
    /// <returns>The Id of the new customer.</returns>
    /// <exception cref="AuthorizationException">The actor may not edit customers.</exception>
    /// <exception cref="ValidationException">A field is missing or has the wrong format.</exception>
    /// <exception cref="BusinessRuleException">The phone, email or identity number is already used.</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public int Create(Employee actor, CustomerDraft draft)
    {
        actor.EnsureCanEditCustomers();

        return _unitOfWork.Execute(() =>
        {
            // Id 0: the database gives the real one, and no stored customer has it, so nothing is left out of
            // the duplicate lookup.
            var customer = new Customer(
                0, draft.FullName, draft.Phone, draft.Email, draft.IdentityNumber, draft.Nationality,
                draft.DateOfBirth, draft.MarketingConsent, draft.Notes, _clock.Now);
            EnsureUnique(customer);
            return _customers.Add(customer);
        });
    }

    /// <summary>
    /// F5.1, edit a customer:
    /// 1. <c>actor.EnsureCanEditCustomers()</c>;
    /// 2. finds the customer;
    /// 3. applies the new fields, which checks them (Q7);
    /// 4. refuses values another customer uses (Q7), leaving this customer out;
    /// 5. saves it. A refusal at any step writes nothing.
    /// </summary>
    /// <exception cref="AuthorizationException">The actor may not edit customers.</exception>
    /// <exception cref="ValidationException">A field is missing or has the wrong format.</exception>
    /// <exception cref="BusinessRuleException">No customer has this Id, or a value is already used.</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public void Update(Employee actor, int customerId, CustomerDraft draft)
    {
        actor.EnsureCanEditCustomers();

        _unitOfWork.Execute(() =>
        {
            Customer customer = FindCustomer(customerId);
            customer.UpdateProfile(
                draft.FullName, draft.Phone, draft.Email, draft.IdentityNumber, draft.Nationality,
                draft.DateOfBirth, draft.MarketingConsent, draft.Notes, _clock.Now);
            EnsureUnique(customer);
            _customers.Update(customer);
        });
    }

    /// <summary>
    /// F5.1, delete a customer:
    /// 1. <c>actor.EnsureCanDeleteCustomers()</c>;
    /// 2. finds the customer;
    /// 3. looks up bookings, tickets (L5), campaigns and interactions, and lets the customer decide (Q13);
    /// 4. deletes it.
    /// </summary>
    /// <exception cref="AuthorizationException">The actor may not delete customers.</exception>
    /// <exception cref="BusinessRuleException">No customer has this Id, or the customer has history (Q13).</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public void Delete(Employee actor, int customerId)
    {
        actor.EnsureCanDeleteCustomers();

        _unitOfWork.Execute(() =>
        {
            Customer customer = FindCustomer(customerId);
            customer.EnsureCanBeDeleted(
                hasStays: _bookings.HasAnyForCustomer(customerId),
                hasTickets: _tickets.HasAnyTicket(customerId),
                inCampaigns: _campaigns.IsTargetOfAny(customerId),
                hasInteractions: _interactions.GetByCustomer(customerId).Count > 0);
            _customers.Delete(customerId);
        });
    }

    /// <summary>
    /// F5.2.5, record a contact with a customer by hand:
    /// 1. <c>actor.EnsureCanEditCustomers()</c> (same permission as editing, agreed 29/11);
    /// 2. finds the customer;
    /// 3. builds the interaction with the actor and the time of the clock, which checks it (the System channel
    ///    is refused because an employee is given);
    /// 4. saves it.
    /// </summary>
    /// <exception cref="AuthorizationException">The actor may not edit customers.</exception>
    /// <exception cref="ValidationException">The summary is empty or the channel is System.</exception>
    /// <exception cref="BusinessRuleException">No customer has this Id.</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public void AddInteraction(Employee actor, int customerId, ContactChannel channel, string summary)
    {
        actor.EnsureCanEditCustomers();

        _unitOfWork.Execute(() =>
        {
            FindCustomer(customerId);
            _interactions.Add(new Interaction(0, customerId, channel, summary, _clock.Now, actor.Id, ticketId: null));
        });
    }

    private Customer FindCustomer(int customerId)
    {
        return _customers.FindById(customerId)
            ?? throw new BusinessRuleException($"Không tìm thấy khách hàng {customerId}.");
    }

    private void EnsureUnique(Customer customer)
    {
        CustomerDuplicates duplicates = _customers.FindDuplicates(customer);
        customer.EnsureUnique(duplicates.PhoneTaken, duplicates.EmailTaken, duplicates.IdentityTaken);
    }
}
