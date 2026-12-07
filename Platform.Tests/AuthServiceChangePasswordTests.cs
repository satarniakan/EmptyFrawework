using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Platform.Application.DTOs;
using Platform.Application.Services;
using Platform.Domain.Identity;

namespace Platform.Tests;

/// <summary>
/// تغییر رمز (برای یوزری که از قبل رمز دارد، مثل ادمین پیش‌فرض):
/// رمز فعلی اشتباه، عدم تطابق تکرار، نقض سیاست رمز جدید، و مسیر موفق.
/// </summary>
public class AuthServiceChangePasswordTests
{
    private static Mock<UserManager<ApplicationUser>> CreateUserManager()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        return new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
    }

    private static AuthService Build(
        Mock<UserManager<ApplicationUser>> users,
        Mock<IApiTokenService>? tokens = null)
    {
        tokens ??= new Mock<IApiTokenService>();
        tokens.Setup(t => t.RevokeAllAsync(It.IsAny<string>())).ReturnsAsync(0);

        var config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var http = new Mock<IHttpContextAccessor>();

        return new AuthService(
            users.Object, null!, null!, null!, null!,
            http.Object, tokens.Object, config, NullLogger<AuthService>.Instance);
    }

    private static Mock<UserManager<ApplicationUser>> WithUser( bool hasPassword = true)
    {
        var users = CreateUserManager();
        var user = new ApplicationUser { Id = "u1", UserName = "Admin" };
        users.Setup(u => u.FindByIdAsync("u1")).ReturnsAsync(user);
        users.Setup(u => u.HasPasswordAsync(user)).ReturnsAsync(hasPassword);
        return users;
    }

    [Fact]
    public async Task ChangePassword_UserNotFound_ReturnsUserNotFound()
    {
        var users = CreateUserManager();
        users.Setup(u => u.FindByIdAsync("missing")).ReturnsAsync((ApplicationUser?)null);
        var service = Build(users);

        var result = await service.ChangePasswordAsync("missing", "old", "new123", "new123");

        Assert.Equal(PasswordChangeStatus.UserNotFound, result.Status);
    }

    [Fact]
    public async Task ChangePassword_NoPasswordSet_ReturnsPasswordNotSet()
    {
        var users = WithUser(hasPassword: false);
        var service = Build(users);

        var result = await service.ChangePasswordAsync("u1", "old", "new123", "new123");

        Assert.Equal(PasswordChangeStatus.PasswordNotSet, result.Status);
    }

    [Fact]
    public async Task ChangePassword_ConfirmMismatch_ReturnsPasswordMismatch()
    {
        var users = WithUser();
        var service = Build(users);

        var result = await service.ChangePasswordAsync("u1", "admin", "new123", "different");

        Assert.Equal(PasswordChangeStatus.PasswordMismatch, result.Status);
        users.Verify(u => u.ChangePasswordAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ChangePassword_WrongCurrent_ReturnsWrongCurrentPassword()
    {
        var users = WithUser();
        users.Setup(u => u.ChangePasswordAsync(It.IsAny<ApplicationUser>(), "wrong", "new123"))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Code = "PasswordMismatch" }));
        var service = Build(users);

        var result = await service.ChangePasswordAsync("u1", "wrong", "new123", "new123");

        Assert.Equal(PasswordChangeStatus.WrongCurrentPassword, result.Status);
    }

    [Fact]
    public async Task ChangePassword_NewPasswordViolatesPolicy_ReturnsChangeFailed()
    {
        var users = WithUser();
        users.Setup(u => u.ChangePasswordAsync(It.IsAny<ApplicationUser>(), "admin", "weak"))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Code = "PasswordRequiresDigit" }));
        var service = Build(users);

        var result = await service.ChangePasswordAsync("u1", "admin", "weak", "weak");

        Assert.Equal(PasswordChangeStatus.ChangeFailed, result.Status);
    }

    [Fact]
    public async Task ChangePassword_Success_RevokesApiTokens()
    {
        var users = WithUser();
        users.Setup(u => u.ChangePasswordAsync(It.IsAny<ApplicationUser>(), "admin", "new123"))
            .ReturnsAsync(IdentityResult.Success);
        var tokens = new Mock<IApiTokenService>();
        tokens.Setup(t => t.RevokeAllAsync("u1")).ReturnsAsync(0);
        var service = Build(users, tokens);

        var result = await service.ChangePasswordAsync("u1", "admin", "new123", "new123");

        Assert.Equal(PasswordChangeStatus.Success, result.Status);
        tokens.Verify(t => t.RevokeAllAsync("u1"), Times.Once);
    }
}