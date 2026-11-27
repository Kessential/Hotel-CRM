using HotelCRM.Domain.Paging;

namespace HotelCRM.GUI.Ui;

/// <summary>Model of the partial <c>_Pager</c>; a record because a partial view cannot take the generic <see cref="PagedResult{T}"/>.</summary>
public sealed record PagerInfo(int Page, int PageCount, int TotalCount)
{
    /// <summary>Takes the numbers of any result page.</summary>
    public static PagerInfo From<T>(PagedResult<T> result)
    {
        return new PagerInfo(result.Request.Page, result.PageCount, result.TotalCount);
    }
}
