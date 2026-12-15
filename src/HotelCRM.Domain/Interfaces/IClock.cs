namespace HotelCRM.Domain.Interfaces;

/// <summary>The current local time. Implemented by TV1 (SystemClock); tests use TV2's FixedClock.</summary>
public interface IClock
{
    /// <summary>The current local date and time.</summary>
    DateTime Now { get; }
}
