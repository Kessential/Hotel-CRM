namespace HotelCRM.GUI.Ui;

/// <summary>
/// The colours a status badge or a tile note may take. A closed list, so both subsystems pick from the
/// same few colours of the theme instead of writing their own; each value is the CSS class
/// <c>hc-tone-{name}</c> in site.css. The colour only repeats what the text already says
/// (09-giao-dien.md 1, "Tiếp cận").
/// </summary>
public enum Tone
{
    /// <summary>Grey: closed, finished, no attention needed (e.g. "Đã đóng", "Đã trả phòng").</summary>
    Neutral,

    /// <summary>Blue: new or waiting (e.g. "Mới", "Đã đặt").</summary>
    Info,

    /// <summary>Green: done well (e.g. "Đã giải quyết", "Đạt SLA").</summary>
    Success,

    /// <summary>Amber: in progress or close to a limit (e.g. "Đang xử lý", "Còn 40 phút").</summary>
    Warning,

    /// <summary>Red: late or refused (e.g. "Quá hạn 2 giờ", "Đã hủy").</summary>
    Danger,

    /// <summary>Brass, the accent of the theme: valued customers (e.g. the "Vàng", "Kim cương" tiers).</summary>
    Accent,
}

/// <summary>Turns a <see cref="Tone"/> into its CSS class, the only place that knows the naming.</summary>
public static class ToneCss
{
    public static string Class(Tone tone)
    {
        return "hc-tone-" + tone.ToString().ToLowerInvariant();
    }
}
