namespace HotelCRM.GUI.Ui;

/// <summary>The chart forms the reports and the home page need (09-giao-dien.md 2.2, R2, R3).</summary>
public enum ChartKind
{
    /// <summary>Bars from a zero baseline: one bar per label, or one group of bars per label for two or three series.</summary>
    Bar,

    /// <summary>One bar per label split into parts, e.g. R2: on time, late, open, overdue per ticket type.</summary>
    StackedBar,

    /// <summary>Parts of one whole, e.g. tickets by type on frm001; one series, at most four slices.</summary>
    Doughnut,
}
