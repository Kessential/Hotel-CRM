using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Loyalty;

namespace HotelCRM.Tests.Loyalty;

/// <summary>Gift pictures (frm204): only site-relative paths without "..", and null goes back to the icon.</summary>
public class RewardImageTests
{
    private static Reward NewReward()
    {
        return new Reward(1, "Voucher spa", 1500, new SilverTier(), 15, true);
    }

    [Theory]
    [InlineData("uploads/rewards/a.jpg")]
    [InlineData("/uploads/../appsettings.json")]
    [InlineData("C:\\Windows\\a.jpg")]
    public void ChangeImage_UnsafePath_ThrowsAndKeepsOldPicture(string path)
    {
        Reward reward = NewReward();
        reward.ChangeImage("/img/rewards/spa.jpg");

        Assert.Throws<ValidationException>(() => reward.ChangeImage(path));

        Assert.Equal("/img/rewards/spa.jpg", reward.ImagePath);
    }

    [Fact]
    public void ChangeImage_Null_RemovesPicture()
    {
        Reward reward = NewReward();
        reward.ChangeImage("/uploads/rewards/3f2a.jpg");

        reward.ChangeImage(null);

        Assert.Null(reward.ImagePath);
    }
}
