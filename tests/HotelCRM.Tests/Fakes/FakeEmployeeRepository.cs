using HotelCRM.Domain.Staff;

namespace HotelCRM.Tests.Fakes;

/// <summary>Agents kept in memory for the unit tests of the ticket service.</summary>
internal sealed class FakeEmployeeRepository : IEmployeeRepository
{
    private readonly Dictionary<int, Agent> _agents = new();

    /// <summary>Stores an active agent.</summary>
    public void Put(Agent agent)
    {
        _agents.Add(agent.Id, agent);
    }

    public Employee? FindById(int id)
    {
        return _agents.GetValueOrDefault(id);
    }

    public Employee? FindByUsername(string username)
    {
        return _agents.Values.FirstOrDefault(agent => agent.Username == username);
    }

    public Agent? FindActiveAgentById(int id)
    {
        return _agents.GetValueOrDefault(id);
    }

    public IReadOnlyList<Agent> FindActiveAgents(string departmentCode)
    {
        return _agents.Values.Where(agent => agent.Department.Code == departmentCode).ToList();
    }
}
