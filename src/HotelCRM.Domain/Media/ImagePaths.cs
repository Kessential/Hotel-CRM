using HotelCRM.Domain.Common;

namespace HotelCRM.Domain.Media;

/// <summary>
/// The one rule for picture paths kept by entities (gifts, room types): a site-relative path, so an entity can
/// never point at another site or climb out of the picture folders.
/// </summary>
public static class ImagePaths
{
    /// <summary>Longest path stored in the database.</summary>
    public const int MaxLength = 200;

    /// <summary>Accepts null (no picture) or a path starting with "/", without "..", at most <see cref="MaxLength"/> long.</summary>
    /// <param name="path">Path to check.</param>
    /// <param name="subject">Vietnamese name of what the picture belongs to, for the message.</param>
    /// <exception cref="ValidationException">The path breaks one of the rules.</exception>
    public static void Ensure(string? path, string subject)
    {
        if (path is not null
            && (!path.StartsWith('/') || path.Contains("..", StringComparison.Ordinal) || path.Length > MaxLength))
        {
            throw new ValidationException($"Đường dẫn ảnh {subject} không hợp lệ.");
        }
    }
}
