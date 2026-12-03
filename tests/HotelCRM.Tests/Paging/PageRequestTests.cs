using HotelCRM.Domain.Paging;

namespace HotelCRM.Tests.Paging;

/// <summary>
/// Page numbers typed in the URL: a huge page must not overflow <see cref="PageRequest.Skip"/> into a negative
/// OFFSET (review of PR #36). Expected values worked out by hand: int.MaxValue / 100 = 21,474,836 pages.
/// </summary>
public class PageRequestTests
{
    [Theory]
    [InlineData(300_000_000, 10, 21_474_836, 214_748_350)]
    [InlineData(int.MaxValue, 100, 21_474_836, 2_147_483_500)]
    [InlineData(3, 10, 3, 20)]
    [InlineData(0, 10, 1, 0)]
    [InlineData(-5, 10, 1, 0)]
    public void Constructor_PageFromUrl_KeepsPageInRangeAndSkipNonNegative(
        int page, int size, int expectedPage, int expectedSkip)
    {
        // Act
        var request = new PageRequest(page, size);

        // Assert
        Assert.Equal(expectedPage, request.Page);
        Assert.Equal(expectedSkip, request.Skip);
    }
}
