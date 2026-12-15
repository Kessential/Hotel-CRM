using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Tests.Fakes;

/// <summary>Observer that only remembers the state changes it was told about.</summary>
internal sealed class RecordingTicketObserver : ITicketObserver
{
    private readonly List<TicketStateChange> _received = new();

    /// <summary>Every change received, in order.</summary>
    public IReadOnlyList<TicketStateChange> Received => _received;

    /// <summary>One entry per call, "From>To".</summary>
    public IReadOnlyList<string> Changes => _received.Select(change => $"{change.FromState}>{change.ToState}").ToList();

    public void OnStateChanged(TicketStateChange change)
    {
        _received.Add(change);
    }
}
