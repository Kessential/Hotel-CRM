using HotelCRM.Domain.Campaigns;
using HotelCRM.Domain.Customers.Queries;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Loyalty;

namespace HotelCRM.GUI.Demo;

/// <summary>TEMPORARY <see cref="ICustomerReportQuery"/> over <see cref="SampleHotelData"/>; replaced by the SQLite report queries.</summary>
public sealed class SampleCustomerReportQuery : ICustomerReportQuery
{
    private readonly SampleHotelData _data;

    /// <summary>Reads from the shared sample store.</summary>
    public SampleCustomerReportQuery(SampleHotelData data)
    {
        _data = data;
    }

    /// <inheritdoc />
    public IReadOnlyList<TierReportRow> GetTierReport()
    {
        lock (_data.Sync)
        {
            return _data.Customers
                .GroupBy(c => c.Tier.Name)
                .Select(g =>
                {
                    HashSet<int> ids = g.Select(c => c.Id).ToHashSet();
                    var lines = _data.Ledger.Where(l => ids.Contains(l.CustomerId)).ToList();
                    return new TierReportRow(
                        g.Key,
                        g.Count(),
                        _data.Bookings.Where(b => ids.Contains(b.CustomerId) && b.Status == BookingStatus.CheckedOut).Sum(b => b.TotalAmount),
                        lines.Where(l => l.Reason != PointReason.Redemption).Sum(l => l.Points),
                        -lines.Where(l => l.Reason == PointReason.Redemption).Sum(l => l.Points));
                })
                .ToList();
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<CampaignReportRow> GetCampaignReport()
    {
        lock (_data.Sync)
        {
            return _data.Campaigns
                .OrderByDescending(c => c.StartDate)
                .Select(c => new CampaignReportRow(
                    c.Id, c.Name, c.SegmentCode, c.StartDate, c.EndDate,
                    c.Targets.Count,
                    c.Targets.Count(t => t.Response is not null),
                    c.Targets.Count(t => t.Response == CampaignResponse.Interested),
                    c.Targets.Count(t => t.Response == CampaignResponse.Booked)))
                .ToList();
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<DashboardSourceRow> GetDashboardSource()
    {
        lock (_data.Sync)
        {
            return _data.Customers
                .OrderBy(c => c.Id)
                .Select(c =>
                {
                    List<Booking> done = _data.Bookings.Where(b => b.CustomerId == c.Id && b.Status == BookingStatus.CheckedOut).ToList();
                    return new DashboardSourceRow(c.Id, c.FullName, c.Tier.Name, done.Count, done.Sum(b => b.TotalAmount),
                        done.Select(b => b.Id).ToList());
                })
                .ToList();
        }
    }

    /// <inheritdoc />
    public HomeStats GetHomeStats(DateTime today)
    {
        lock (_data.Sync)
        {
            DateTime day = today.Date;
            return new HomeStats(
                _data.Customers.Count,
                _data.Bookings.Count(b => b.Status == BookingStatus.CheckedIn),
                _data.Bookings.Count(b => b.Status == BookingStatus.Reserved && b.CheckInDate == day),
                _data.Bookings.Count(b => b.Status == BookingStatus.CheckedIn && b.CheckOutDate == day));
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<BirthdaySourceRow> GetCustomersBornIn(IReadOnlyCollection<int> months)
    {
        lock (_data.Sync)
        {
            return _data.Customers
                .Where(c => c.DateOfBirth is DateTime dob && months.Contains(dob.Month))
                .Select(c => new BirthdaySourceRow(c.Id, c.FullName, c.Tier.Name, c.Phone, c.Email, c.DateOfBirth!.Value))
                .ToList();
        }
    }
}
