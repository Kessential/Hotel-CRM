using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Tests.Fakes;

/// <summary>
/// A clock that always gives the same time, so tests on deadlines and periods (SLA due time, the reopen
/// window, "not back for N days", stays that end today) give the same result on every run. Shared by
/// the unit and integration tests of both members.
/// </summary>
internal sealed class FixedClock : IClock
{
    /// <summary>Creates a clock stopped at <paramref name="now"/>.</summary>
    public FixedClock(DateTime now)
    {
        Now = now;
    }

    /// <inheritdoc />
    public DateTime Now { get; }
}
