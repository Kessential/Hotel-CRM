using System.Globalization;

namespace HotelCRM.GUI.Ui;

/// <summary>
/// The one set of display formats for both subsystems (09-giao-dien.md 1, "Định dạng"). Pages call these
/// instead of formatting by hand, so a money cell or a date looks the same on every page.
/// Numbers use the Vietnamese culture (dot between thousands, comma before decimals); dates use a fixed
/// pattern, so they do not depend on the culture of the machine the app runs on.
/// </summary>
public static class Fmt
{
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    /// <summary>VND amount, no decimals, no "đ" (the column title says "(đ)"): 2200000 gives "2.200.000".</summary>
    public static string Money(decimal amount)
    {
        return amount.ToString("#,##0", Vietnamese);
    }

    /// <summary>Whole number with thousands separators: 15000 gives "15.000".</summary>
    public static string Number(int value) => Number((long)value);

    /// <summary>Formats whole numbers, including tier totals above Int32.MaxValue.</summary>
    public static string Number(long value)
    {
        return value.ToString("#,##0", Vietnamese);
    }

    /// <summary>Rate from 0 to 1 with one decimal: 0.4286 gives "42,9%".</summary>
    public static string Percent(decimal rate)
    {
        return (rate * 100m).ToString("0.0", Vietnamese) + "%";
    }

    /// <summary>
    /// Average survey score (1-5) with two decimals: 3.8667 gives "3,87". The services return the average
    /// unrounded (review of PR #33); rounding happens here, only for display.
    /// </summary>
    public static string Score(decimal score)
    {
        return score.ToString("0.00", Vietnamese);
    }

    /// <summary>Date as dd/MM/yyyy: 5 Dec 2026 gives "05/12/2026".</summary>
    public static string Date(DateTime value)
    {
        return value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    }

    /// <summary>Point in time as dd/MM/yyyy HH:mm: "05/12/2026 14:30".</summary>
    public static string DateAndTime(DateTime value)
    {
        return value.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
    }
}
