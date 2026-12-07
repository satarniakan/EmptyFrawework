using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Platform.Domain.Identity;

namespace Platform.Infrastructure;

/// <summary>
/// یوزر bootstrap برای ورود با نام کاربری/رمز روی دیتابیس خالی: «Admin» با رمز «admin»
/// و نقش ادمین. فقط وقتی ساخته می‌شود که نام کاربری Admin وجود نداشته باشد، تا رمزِ
/// عوض‌شده توسط کاربر در ری‌استارت‌های بعدی بازنشانی نشود.
/// </summary>
public static class DefaultAdminSeeder
{
    public const string DefaultUserName = "Admin";
    private const string DefaultPassword = "admin";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        if (await userManager.FindByNameAsync(DefaultUserName) is not null) return;

        var user = new ApplicationUser
        {
            UserName = DefaultUserName,
            FullName = "ادمین پیش‌فرض",
            EmailConfirmed = true
        };

        var createResult = await userManager.CreateAsync(user);
        if (!createResult.Succeeded)
            throw new InvalidOperationException(
                $"ساخت یوزر پیش‌فرض «{DefaultUserName}» ناموفق بود: {string.Join("; ", createResult.Errors.Select(e => e.Description))}");

        // رمز bootstrap عمداً با هش مستقیم می‌نشیند نه CreateAsync(user, password):
        // «admin» از سیاست رمز (۶ کاراکتر + رقم) رد نمی‌شود و این حساب فقط برای ورود
        // اولیه است؛ کاربر باید آن را از پروفایل عوض کند (ChangePasswordAsync سیاست را اعمال می‌کند).
        user.PasswordHash = userManager.PasswordHasher.HashPassword(user, DefaultPassword);
        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
            throw new InvalidOperationException(
                $"تعیین رمز یوزر پیش‌فرض ناموفق بود: {string.Join("; ", updateResult.Errors.Select(e => e.Description))}");

        var roleResult = await userManager.AddToRoleAsync(user, Roles.Admin);
        if (!roleResult.Succeeded)
            throw new InvalidOperationException(
                $"افزودن نقش ادمین به یوزر پیش‌فرض ناموفق بود: {string.Join("; ", roleResult.Errors.Select(e => e.Description))}");
    }
}