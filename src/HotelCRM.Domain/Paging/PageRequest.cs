namespace HotelCRM.Domain.Paging;

/// <summary>
/// Which page of a list to read and in which order (PLAN 5.1: paging and sorting are done by the database,
/// <c>LIMIT/OFFSET</c>). Shared by the list queries of both subsystems.
/// <see cref="Sort"/> is only a key such as "name": each query maps the keys it allows to a column and falls
/// back to its default order for any other value, so a key typed in the URL never reaches the SQL text.
/// </summary>
public sealed record PageRequest
{
    /// <summary>Rows per page when the caller does not say.</summary>
    public const int DefaultSize = 10;

    // Upper bound so a hand-edited URL cannot ask for the whole table in one page.
    private const int MaxSize = 100;

    /// <summary>
    /// Highest page number kept. <see cref="Skip"/> is at most (MaxPage - 1) * MaxSize, which stays inside
    /// <see cref="int"/>, so a huge page in the URL cannot overflow it into a negative OFFSET.
    /// </summary>
    public const int MaxPage = int.MaxValue / MaxSize;

    /// <summary>
    /// Creates a request from values that come from the URL: the page is kept between 1 and
    /// <see cref="MaxPage"/> and the size between 1 and 100, so a wrong value shows a valid page instead of an
    /// error. A page past the last one simply has no rows.
    /// </summary>
    /// <param name="page">1-based page number.</param>
    /// <param name="size">Rows per page.</param>
    /// <param name="sort">Sort key chosen by the user, or null for the query's default order.</param>
    /// <param name="descending">Whether to sort from high to low.</param>
    public PageRequest(int page, int size = DefaultSize, string? sort = null, bool descending = false)
    {
        Page = Math.Clamp(page, 1, MaxPage);
        Size = Math.Clamp(size, 1, MaxSize);
        Sort = string.IsNullOrWhiteSpace(sort) ? null : sort.Trim();
        Descending = descending;
    }

    /// <summary>1-based page number.</summary>
    public int Page { get; }

    /// <summary>Rows per page: the LIMIT of the SQL query.</summary>
    public int Size { get; }

    /// <summary>Sort key, or null for the default order.</summary>
    public string? Sort { get; }

    /// <summary>Whether to sort from high to low.</summary>
    public bool Descending { get; }

    /// <summary>Rows to skip before this page: the OFFSET of the SQL query.</summary>
    public int Skip => (Page - 1) * Size;
}
