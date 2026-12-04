namespace HotelCRM.Domain.Tickets.States;

/// <summary>
/// A finished ticket ("Đã đóng"). Closed is final: this class overrides no action, so every action falls
/// back to the base class and is refused (Q1).
/// </summary>
public sealed class ClosedState : TicketState
{
    /// <summary>Value of <see cref="Name"/> for this state.</summary>
    public const string StateName = "Closed";

    /// <inheritdoc />
    public override string Name => StateName;

    /// <inheritdoc />
    public override string DisplayName => "Đã đóng";

    /// <summary>False.</summary>
    public override bool IsActive => false;

    /// <summary>True.</summary>
    public override bool IsClosed => true;
}
