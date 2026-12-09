using HotelCRM.Domain.Interfaces;

namespace HotelCRM.Tests.Fakes;

/// <summary>
/// TC1-12: an observer that fails, as a write of the customer subsystem could. Registered after the goodwill
/// observer, so the points line is already written in the transaction when it throws.
/// </summary>
internal sealed class ThrowingTicketObserver : ITicketObserver
{
    /// <summary>The message of the thrown exception, for the test to recognise it.</summary>
    public const string Message = "Observer failed on purpose (TC1-12).";

    /// <inheritdoc />
    public void OnStateChanged(TicketStateChange change)
    {
        throw new InvalidOperationException(Message);
    }
}
