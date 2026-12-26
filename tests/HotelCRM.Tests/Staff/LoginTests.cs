using System.Diagnostics;
using HotelCRM.BLL.Security;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Staff;
using HotelCRM.Tests.Fakes;

namespace HotelCRM.Tests.Staff;

/// <summary>
/// F1.1.1: <see cref="AuthService.Login"/> must not tell which usernames exist, neither by its message nor by how long
/// it takes (review of 16/12, finding A1). Not one of the TC1 cases of <c>10-kiem-thu.md</c>, so no TC trait.
/// </summary>
public class LoginTests
{
    private const string Password = "An@12345";
    private const string WrongPassword = "Sai@12345";

    [Fact]
    public void Login_UnknownUsername_ThrowsSameMessageAsWrongPassword()
    {
        // Arrange
        AuthService auth = AuthWithAn();

        // Act
        var unknown = Assert.Throws<BusinessRuleException>(() => auth.Login("khongco", WrongPassword));
        var wrong = Assert.Throws<BusinessRuleException>(() => auth.Login("an", WrongPassword));

        // Assert
        Assert.Equal("Tên đăng nhập hoặc mật khẩu không đúng.", unknown.Message);
        Assert.Equal(wrong.Message, unknown.Message);
    }

    [Fact]
    public void Login_UnknownUsername_TakesAboutAsLongAsWrongPassword()
    {
        // Arrange: one attempt of each first, so that neither JIT nor a first-use hash is measured.
        AuthService auth = AuthWithAn();
        Fastest(() => auth.Login("an", WrongPassword));
        Fastest(() => auth.Login("khongco", WrongPassword));

        // Act
        TimeSpan wrongPassword = Fastest(() => auth.Login("an", WrongPassword));
        TimeSpan unknownUser = Fastest(() => auth.Login("khongco", WrongPassword));

        // Assert: a wrong password costs the 100 000 PBKDF2 rounds. An unknown username that skipped them answered
        // thousands of times faster; half the time is a wide margin for a busy machine.
        Assert.True(
            unknownUser >= wrongPassword / 2,
            $"Tên không tồn tại: {unknownUser.TotalMilliseconds} ms; sai mật khẩu: {wrongPassword.TotalMilliseconds} ms.");
    }

    // Shortest of three refused attempts: the minimum is the least disturbed by other work on the machine.
    private static TimeSpan Fastest(Action attempt)
    {
        TimeSpan fastest = TimeSpan.MaxValue;
        for (int i = 0; i < 3; i++)
        {
            var watch = Stopwatch.StartNew();
            Assert.Throws<BusinessRuleException>(attempt);
            watch.Stop();
            if (watch.Elapsed < fastest)
            {
                fastest = watch.Elapsed;
            }
        }

        return fastest;
    }

    private static AuthService AuthWithAn()
    {
        string salt = PasswordHasher.GenerateSalt();
        var employees = new FakeEmployeeRepository();
        employees.Put(new Agent(4, "Nguyễn Văn An", "0901000004", "an@hotel.example", "an",
            PasswordHasher.Hash(Password, salt), salt, new Department(1, "GUEST", "Quan hệ khách hàng")));
        return new AuthService(employees);
    }
}
