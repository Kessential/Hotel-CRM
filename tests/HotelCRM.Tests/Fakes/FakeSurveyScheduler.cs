using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Tests.Fakes;

/// <summary>
/// Hand-written stand-in for the survey subsystem in the check-out tests. It records each call, so a
/// test can check that check-out asked for a survey (TC2-11 until TV1's SurveyScheduler is ready), and
/// it can be told to fail, so a test can check that check-out rolls back as a whole (TC2-12).
/// </summary>
internal sealed class FakeSurveyScheduler : ISurveyScheduler
{
    private readonly List<(int BookingId, DateTime CheckedOutAt)> _calls = new();
    private Exception? _failure;

    /// <summary>The calls received so far, in order.</summary>
    public IReadOnlyList<(int BookingId, DateTime CheckedOutAt)> Calls => _calls;

    /// <summary>Makes every later call throw <paramref name="failure"/> instead of recording it.</summary>
    public void FailWith(Exception failure)
    {
        _failure = failure;
    }

    public void ScheduleFor(int bookingId, DateTime checkedOutAt)
    {
        if (_failure is not null)
        {
            throw _failure;
        }

        _calls.Add((bookingId, checkedOutAt));
    }
}
