using System.ComponentModel.DataAnnotations;

namespace SchoolAdmissions.Core.DTOs;

/// <summary>
/// Data transfer object representing a request to login.
/// </summary>
public sealed class LoginRequest
{
    /// <summary>
    /// The unique username or official ID of the staff member.
    /// </summary>
    /// <example>erodriguez_staff</example>
    [Required]
    public required string StaffId { get; set; }

    /// <summary>
    /// The account password.
    /// </summary>
    /// <example>securePassword123</example>
    [Required]
    public required string Password { get; set; }

    /// <summary>
    /// Indicates whether to extend the session duration and keep the user logged in.
    /// </summary>
    /// <example>true</example>
    public bool RememberMe { get; set; }
}

/// <summary>
/// Data transfer object representing the successful login response.
/// </summary>
public sealed class LoginResponse
{
    /// <summary>
    /// The generated JWT bearer token.
    /// </summary>
    /// <example>eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...</example>
    public required string Token { get; set; }

    /// <summary>
    /// The expiration time of the token in seconds.
    /// </summary>
    /// <example>86400</example>
    public int ExpiresIn { get; set; }

    /// <summary>
    /// The profile information of the authenticated user.
    /// </summary>
    public required UserProfile User { get; set; }
}

/// <summary>
/// Profile details of an authenticated user.
/// </summary>
public sealed class UserProfile
{
    /// <summary>
    /// The official unique employee identifier.
    /// </summary>
    /// <example>EDU-2024-0082</example>
    public required string EmployeeId { get; set; }

    /// <summary>
    /// The username of the user.
    /// </summary>
    /// <example>erodriguez_staff</example>
    public required string Username { get; set; }

    /// <summary>
    /// The full name of the user.
    /// </summary>
    /// <example>Dr. Elena Rodriguez</example>
    public required string Name { get; set; }

    /// <summary>
    /// The official email address of the user.
    /// </summary>
    /// <example>e.rodriguez@academic.edu</example>
    public required string Email { get; set; }

    /// <summary>
    /// The role assigned to the user.
    /// </summary>
    /// <example>Admissions Officer</example>
    public required string Role { get; set; }

    /// <summary>
    /// The contact phone number of the user.
    /// </summary>
    /// <example>+1 (555) 019-2834</example>
    public required string Phone { get; set; }

    /// <summary>
    /// The department the user belongs to.
    /// </summary>
    /// <example>Admissions &amp; Enrollment</example>
    public required string Dept { get; set; }

    /// <summary>
    /// The date of the last password reset.
    /// </summary>
    /// <example>Jun 15, 2026</example>
    public string? LastPasswordReset { get; set; }

    /// <summary>
    /// Indicates whether two-factor authentication is enabled for the user.
    /// </summary>
    /// <example>false</example>
    public bool TwoFactorEnabled { get; set; }

    /// <summary>
    /// The timestamp of the user's last login.
    /// </summary>
    /// <example>2026-06-28T15:22:33Z</example>
    public DateTimeOffset? LastLogin { get; set; }

    /// <summary>
    /// The IP address from which the user last logged in.
    /// </summary>
    /// <example>192.168.1.5</example>
    public string? LastLoginIp { get; set; }

    /// <summary>
    /// Indicates whether the user must reset their password on first login.
    /// </summary>
    /// <example>false</example>
    public bool MustResetPassword { get; set; }
}

/// <summary>
/// Data transfer object representing the successful logout response.
/// </summary>
public sealed class LogoutResponse
{
    /// <summary>
    /// Confirmation message of successful logout.
    /// </summary>
    /// <example>Logged out successfully</example>
    public required string Message { get; set; }
}



/// <summary>
/// Data transfer object representing a request to change the account password.
/// </summary>
public sealed class ChangePasswordRequest
{
    /// <summary>
    /// The user's current password.
    /// </summary>
    /// <example>securePassword123</example>
    [Required]
    public required string CurrentPassword { get; set; }

    /// <summary>
    /// The new password to set for the user's account.
    /// </summary>
    /// <example>newSecurePassword123</example>
    [Required]
    [MinLength(6)]
    public required string NewPassword { get; set; }
}

/// <summary>
/// Data transfer object representing a request to initiate a password reset.
/// </summary>
public sealed class ForgotPasswordRequest
{
    /// <summary>
    /// The staff member's email address, username, or employee ID.
    /// </summary>
    /// <example>e.rodriguez@academic.edu</example>
    [Required]
    public required string EmailOrStaffId { get; set; }
}

/// <summary>
/// Data transfer object representing the response for a password reset request.
/// </summary>
public sealed class ForgotPasswordResponse
{
    /// <summary>
    /// Confirmation message.
    /// </summary>
    /// <example>If your account exists, a password reset link has been dispatched to your email.</example>
    public required string Message { get; set; }
}

/// <summary>
/// Data transfer object representing a request to finalize a password reset with a reset token.
/// </summary>
public sealed class ResetPasswordRequest
{
    /// <summary>
    /// The password reset token or out-of-band verification code.
    /// </summary>
    /// <example>4a7b9c...</example>
    [Required]
    public required string Token { get; set; }

    /// <summary>
    /// The new password to set for the account.
    /// </summary>
    /// <example>newSuperSecret123!</example>
    [Required]
    [MinLength(6)]
    public required string NewPassword { get; set; }

    /// <summary>
    /// Optional email or staff identifier for dev/mock mode or audit tracking.
    /// </summary>
    /// <example>e.rodriguez@academic.edu</example>
    public string? EmailOrStaffId { get; set; }
}

/// <summary>
/// Data transfer object representing the response after a successful password reset.
/// </summary>
public sealed class ResetPasswordResponse
{
    /// <summary>
    /// Confirmation message.
    /// </summary>
    /// <example>Password has been successfully reset. You may now log in with your new password.</example>
    public required string Message { get; set; }
}

