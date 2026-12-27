using HotelCRM.BLL.Security;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Staff;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Staff;

/// <summary>
/// F1.1.2: <see cref="AuthService.ChangePassword"/> with the messages of <c>04-quy-tac.md</c> section 2.4 (P3-M8).
/// Not one of the TC1 cases of <c>10-kiem-thu.md</c>, so no TC trait.
/// </summary>
public class ChangePasswordTests
{
    private const string CurrentPassword = "An@12345";

    private readonly FakeEmployeeRepository _employees = new();

    [Fact]
    public void ChangePassword_WrongCurrentPassword_ThrowsBusinessRuleAndSavesNothing()
    {
        // Arrange
        Employee an = AnWithPassword();

        // Act
        var exception = Assert.Throws<BusinessRuleException>(
            () => new AuthService(_employees).ChangePassword(an, "Sai@12345", "MoiMoi@123"));

        // Assert
        Assert.Equal("Mật khẩu hiện tại không đúng.", exception.Message);
        Assert.Empty(_employees.Saved);
        Assert.True(PasswordHasher.Verify(CurrentPassword, an.PasswordHash, an.Salt));
    }

    [Fact]
    public void ChangePassword_NewPasswordSevenChars_ThrowsValidationAndSavesNothing()
    {
        // Arrange
        Employee an = AnWithPassword();

        // Act: 7 characters, one short of the minimum.
        var exception = Assert.Throws<ValidationException>(
            () => new AuthService(_employees).ChangePassword(an, CurrentPassword, "Moi@123"));

        // Assert
        Assert.Equal("Mật khẩu mới phải có ít nhất 8 ký tự.", exception.Message);
        Assert.Empty(_employees.Saved);
    }

    [Fact]
    public void ChangePassword_RightCurrentAndEightChars_SavesNewHashWithNewSalt()
    {
        // Arrange
        Employee an = AnWithPassword();
        _employees.Put(an);
        string oldSalt = an.Salt;

        // Act
        new AuthService(_employees).ChangePassword(an, CurrentPassword, "Moi@1234");

        // Assert: the new password works, the old one no longer does, and the salt is a new one.
        Employee saved = Assert.Single(_employees.Saved);
        Assert.True(PasswordHasher.Verify("Moi@1234", saved.PasswordHash, saved.Salt));
        Assert.False(PasswordHasher.Verify(CurrentPassword, saved.PasswordHash, saved.Salt));
        Assert.NotEqual(oldSalt, saved.Salt);
    }

    private static Employee AnWithPassword()
    {
        string salt = PasswordHasher.GenerateSalt();
        return new Agent(4, "Nguyễn Văn An", "0901000004", "an@hotel.example", "an",
            PasswordHasher.Hash(CurrentPassword, salt), salt, new Department(1, "GUEST", "Quan hệ khách hàng"));
    }
}
