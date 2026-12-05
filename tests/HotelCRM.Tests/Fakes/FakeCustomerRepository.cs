using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Paging;

namespace HotelCRM.Tests.Fakes;

/// <summary>Customers kept in memory. A test sets <see cref="Duplicates"/> to say what the lookup of Q7 finds.</summary>
internal sealed class FakeCustomerRepository : ICustomerRepository
{
    private readonly Dictionary<int, Customer> _customers = new();

    public CustomerDuplicates Duplicates { get; set; } = new(false, false, false);

    public List<Customer> Added { get; } = new();

    public List<int> Updated { get; } = new();

    public List<int> Deleted { get; } = new();

    public List<CustomerSegmentSource> SegmentSources { get; } = new();

    public void Put(Customer customer)
    {
        _customers[customer.Id] = customer;
    }

    public Customer? FindById(int id)
    {
        return _customers.GetValueOrDefault(id);
    }

    public CustomerDuplicates FindDuplicates(Customer customer)
    {
        return Duplicates;
    }

    public int Add(Customer customer)
    {
        Added.Add(customer);
        return 100 + Added.Count;
    }

    public void Update(Customer customer)
    {
        Updated.Add(customer.Id);
    }

    public void Delete(int id)
    {
        Deleted.Add(id);
        _customers.Remove(id);
    }

    public IReadOnlyList<Customer> FindByIds(IReadOnlyCollection<int> ids)
    {
        return _customers.Values.Where(customer => ids.Contains(customer.Id)).OrderBy(customer => customer.Id).ToList();
    }

    public IReadOnlyList<Customer> Search(string keyword, int limit)
    {
        throw new NotSupportedException();
    }

    public IReadOnlyList<int> FindIds(string keyword)
    {
        throw new NotSupportedException();
    }

    public PagedResult<CustomerRow> SearchPage(CustomerFilter filter, PageRequest page)
    {
        throw new NotSupportedException();
    }

    public IReadOnlyList<CustomerSegmentSource> GetSegmentSources()
    {
        return SegmentSources;
    }
}
