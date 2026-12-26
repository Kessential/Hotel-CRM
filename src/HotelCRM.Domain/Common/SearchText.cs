using System.Globalization;
using System.Text;

namespace HotelCRM.Domain.Common;

/// <summary>How a name or a title is compared with what the user typed: case and Vietnamese accents do not count.</summary>
public static class SearchText
{
    /// <summary>"Đỗ Minh" → "do minh". Used by the filters in memory and, as <c>hc_fold</c>, by the SQL ones.</summary>
    /// <param name="text">A name, a title or a keyword.</param>
    public static string Fold(string text)
    {
        // Decomposing (FormD) splits an accented letter into the letter and its marks, which are then dropped; "đ" is a
        // letter of its own and does not split, so it is replaced by hand.
        IEnumerable<char> letters = text.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark);
        return string.Concat(letters).ToLowerInvariant().Replace('đ', 'd');
    }
}
