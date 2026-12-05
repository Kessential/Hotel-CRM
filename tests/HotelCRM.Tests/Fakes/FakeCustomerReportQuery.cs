using HotelCRM.Domain.Customers;

namespace HotelCRM.Tests.Fakes;

/// <summary>Returns the R3 rows a test puts in and remembers the ranges it was asked for.</summary>
internal sealed class FakeCustomerReportQuery : ICustomerReportQuery
{
    public List<TierReportRow> TierRows { get; } = new();

    public List<(DateTime? From, DateTime? To)> TierRanges { get; } = new();

    public IReadOnlyList<TierReportRow> GetTierReport(DateTime? from, DateTime? to)
    {
        TierRanges.Add((from, to));
        return TierRows;
    }

    public IReadOnlyList<CustomerSpendingRow> GetCustomerSpending(string? keyword, string? tierName)
    {
        throw new NotSupportedException();
    }
}
