using HotelCRM.Domain.Customers;

namespace HotelCRM.GUI.Customers;

/// <summary>
/// The countries offered in the "Quốc tịch" box of frm201, so the same country is always written the same way. The Domain
/// accepts any text (Q7), hence <see cref="With"/> for a customer saved with another one.
/// </summary>
public static class Nationalities
{
    private static readonly string[] Others =
    [
        "Anh", "Ấn Độ", "Canada", "Campuchia", "Đài Loan", "Đức", "Hà Lan", "Hàn Quốc", "Hồng Kông", "Indonesia", "Lào",
        "Malaysia", "Mỹ", "New Zealand", "Nga", "Nhật Bản", "Pháp", "Philippines", "Singapore", "Tây Ban Nha", "Thái Lan",
        "Thụy Điển", "Thụy Sĩ", "Trung Quốc", "Úc", "Ý",
    ];

    /// <summary>Việt Nam first, the others after it, and <paramref name="saved"/> at the end when it is not one of them.</summary>
    public static IEnumerable<string> With(string? saved)
    {
        IEnumerable<string> list = Others.Prepend(Customer.VietnameseNationality);
        return string.IsNullOrEmpty(saved) || list.Contains(saved) ? list : list.Append(saved);
    }
}
