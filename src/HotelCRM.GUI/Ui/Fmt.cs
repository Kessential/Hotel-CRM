using System.Globalization;

namespace HotelCRM.GUI.Ui;

/// <summary>
/// Display formats shared by every page: money #,##0 (2.200.000), dates dd/MM/yyyy and the codes shown
/// to users (KH001, ĐP0412). Pages call these instead of formatting by hand so both subsystems look alike.
/// </summary>
public static class Fmt
{
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    /// <summary>VND amount without decimals: 2200000 gives "2.200.000".</summary>
    public static string Money(decimal amount)
    {
        return amount.ToString("#,##0", Vietnamese);
    }

    /// <summary>Whole number with thousands separators: 15000 gives "15.000".</summary>
    public static string Number(int value)
    {
        return value.ToString("#,##0", Vietnamese);
    }

    /// <summary>Point change with its sign: "+120", "-1.200".</summary>
    public static string SignedNumber(int value)
    {
        return (value > 0 ? "+" : string.Empty) + Number(value);
    }

    /// <summary>Rate from 0 to 1 as a whole percentage: 0.4286 gives "43%".</summary>
    public static string Percent(decimal rate)
    {
        return Math.Round(rate * 100m).ToString("0", Vietnamese) + "%";
    }

    /// <summary>Survey score with two decimals (10-kiem-thu.md 5.1): 3.8667 gives "3,87".</summary>
    public static string Score(decimal score)
    {
        return score.ToString("0.00", Vietnamese);
    }

    /// <summary>Date as dd/MM/yyyy.</summary>
    public static string Date(DateTime value)
    {
        return value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    }

    /// <summary>Date and time as dd/MM/yyyy HH:mm.</summary>
    public static string DateTime(DateTime value)
    {
        return value.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
    }

    /// <summary>Customer code shown on screens: 1 gives "KH001".</summary>
    public static string CustomerCode(int id)
    {
        return $"KH{id:000}";
    }

    /// <summary>Booking code shown on screens: 412 gives "ĐP0412".</summary>
    public static string BookingCode(int id)
    {
        return $"ĐP{id:0000}";
    }

    /// <summary>Redemption code shown on screens: 4 gives "DQ0004".</summary>
    public static string RedemptionCode(int id)
    {
        return $"DQ{id:0000}";
    }

    /// <summary>Hides all but the last 4 characters of an identity number: "••••••••2345".</summary>
    public static string MaskIdentity(string identity)
    {
        return identity.Length <= 4 ? identity : new string('•', identity.Length - 4) + identity[^4..];
    }

    /// <summary>Two letters for an avatar from the last two words of a name: "Trần Minh Đức" gives "MĐ".</summary>
    public static string Initials(string fullName)
    {
        string[] words = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return string.Concat(words.TakeLast(2).Select(w => char.ToUpper(w[0], Vietnamese)));
    }
}
