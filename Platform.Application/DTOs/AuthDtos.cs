namespace Platform.Application.DTOs;

public record PasswordLoginResult(bool Succeeded);

public record OtpVerificationResult(bool Succeeded, bool IsNewUser);

public enum ProfileUpdateStatus
{
    Success,
    UserNotFound,
    FullNameTooLong,
    EmailAlreadyExists,
    EmailUpdateFailed,
    PasswordAlreadySet,
    PasswordMismatch,
    PasswordUpdateFailed,

    /// <summary>نشست جانشین (ادمینِ به‌جای کاربر) حق تعیین رمز ندارد.</summary>
    ImpersonationBlocked
}

public record ProfileUpdateResult(ProfileUpdateStatus Status);

public enum PasswordResetStatus
{
    Success,
    InvalidOtp,
    UserNotFound,
    PasswordMismatch,
    ResetFailed
}

public record PasswordResetResult(PasswordResetStatus Status, string? UserId = null);

public enum PasswordChangeStatus
{
    Success,
    UserNotFound,
    PasswordNotSet,
    WrongCurrentPassword,
    PasswordMismatch,
    ChangeFailed,
    ImpersonationBlocked
}

public record PasswordChangeResult(PasswordChangeStatus Status);

/// <summary>
/// پروفایل پایهٔ کاربر. عمداً فقط شماره، ایمیل، نام و وضعیت رمز است؛ هر فیلد دامنه‌ای
/// (آدرس، سازمان، …) باید در ماژول پروژهٔ مصرف‌کننده تعریف شود.
/// </summary>
public record UserProfileDto(
    string? UserName,
    string? PhoneNumber,
    string? FullName,
    string? Email,
    bool HasPassword);