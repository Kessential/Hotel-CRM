namespace HotelCRM.BLL.Reporting;

/// <summary>How a column is formatted.</summary>
public enum ReportColumnKind
{
    /// <summary>Text, left aligned.</summary>
    Text,

    /// <summary>A count (whole number types) or an average (decimal types, two decimals).</summary>
    Number,

    /// <summary>VND amount without decimals.</summary>
    Money,

    /// <summary>Date as dd/MM/yyyy.</summary>
    Date,

    /// <summary>Rate from 0 to 1, shown as a percentage with one decimal.</summary>
    Percent,
}
