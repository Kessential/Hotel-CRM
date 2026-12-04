using HotelCRM.Domain.Tickets;

namespace HotelCRM.Tests.Fakes;

/// <summary>
/// Ticket repository for the EmployeeService tests, which only read the active tickets of a department.
/// The other members belong to the ticket service tests and are not used here.
/// </summary>
internal sealed class FakeTicketRepository : ITicketRepository
{
    private readonly Dictionary<int, List<SupportTicket>> _activeByDepartment = new();

    /// <summary>Gives the tickets <see cref="GetActiveByDepartment"/> returns for a department.</summary>
    public void PutActive(int departmentId, params SupportTicket[] tickets)
    {
        _activeByDepartment[departmentId] = tickets.ToList();
    }

    public IReadOnlyList<SupportTicket> GetActiveByDepartment(int departmentId) =>
        _activeByDepartment.GetValueOrDefault(departmentId) ?? [];

    public int Add(SupportTicket ticket) => throw new NotSupportedException();

    public void Update(SupportTicket ticket) => throw new NotSupportedException();

    public SupportTicket? FindById(int id) => throw new NotSupportedException();

    public void AddLog(TicketLog log) => throw new NotSupportedException();

    public IReadOnlyDictionary<int, int> CountActiveTicketsByAgent(string departmentCode) =>
        throw new NotSupportedException();
}
