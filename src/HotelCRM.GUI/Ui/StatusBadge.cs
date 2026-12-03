namespace HotelCRM.GUI.Ui;

/// <summary>
/// Model of the partial <c>_StatusBadge</c>: a coloured label for a state, an SLA deadline, a stay or a
/// membership tier (PLAN 5.1). Each subsystem maps its own states to a badge next to its pages (TV1 the
/// ticket states and SLA, TV2 the tiers and bookings); this record only fixes how a badge looks.
/// </summary>
/// <param name="Text">What the badge says, always shown, so the badge reads without its colour.</param>
/// <param name="Tone">Colour of the badge.</param>
public sealed record StatusBadge(string Text, Tone Tone);
