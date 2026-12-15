using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Tests.Fakes;

/// <summary>Names a test declares; <see cref="Requests"/> keeps the id list of every call.</summary>
internal sealed class FakeEmployeeDirectory : IEmployeeDirectory
{
    public Dictionary<int, string> Names { get; } = new();

    public List<int[]> Requests { get; } = new();

    public IReadOnlyDictionary<int, string> GetNames(IReadOnlyCollection<int> employeeIds)
    {
        Requests.Add(employeeIds.ToArray());
        return Names.Where(pair => employeeIds.Contains(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value);
    }
}
