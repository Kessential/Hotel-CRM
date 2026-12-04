using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Tickets;
using HotelCRM.Domain.Tickets.States;

namespace HotelCRM.Tests.Fakes;

/// <summary>Observer that only remembers the state changes it was told about.</summary>
internal sealed class RecordingTicketObserver : ITicketObserver
{
    private readonly List<string> _changes = new();

    /// <summary>One entry per call, "From>To".</summary>
    public IReadOnlyList<string> Changes => _changes;

    public void OnStateChanged(SupportTicket ticket, TicketState from, TicketState to)
    {
        _changes.Add($"{from.Name}>{to.Name}");
    }
}
