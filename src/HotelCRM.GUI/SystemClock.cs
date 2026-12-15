using HotelCRM.Domain.Interfaces;

namespace HotelCRM.GUI;

/// <summary>
/// The real clock. It lives in the GUI because only the running app should read the machine time;
/// the Domain and the BLL receive <see cref="IClock"/> and tests give them a fixed one.
/// </summary>
public sealed class SystemClock : IClock
{
    /// <summary>The machine's current local date and time.</summary>
    public DateTime Now => DateTime.Now;
}
