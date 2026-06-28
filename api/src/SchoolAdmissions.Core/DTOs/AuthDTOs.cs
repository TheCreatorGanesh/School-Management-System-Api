using System.ComponentModel.DataAnnotations;

namespace SchoolAdmissions.Core.DTOs;

public sealed class LoginRequest
{
    [Required]
    public required string StaffId { get; set; }

    [Required]
    public required string Password { get; set; }

    public bool RememberMe { get; set; }
}

public sealed class LoginResponse
{
    public required string Token { get; set; }
    public int ExpiresIn { get; set; }
    public required UserProfile User { get; set; }
}

public sealed class UserProfile
{
    public required string EmployeeId { get; set; }
    public required string Username { get; set; }
    public required string AdminName { get; set; }
    public required string AdminEmail { get; set; }
    public required string AdminRole { get; set; }
    public required string AdminPhone { get; set; }
    public required string AdminDept { get; set; }
    public string? LastPasswordReset { get; set; }
    public bool TwoFactorEnabled { get; set; }
    public DateTimeOffset? LastLogin { get; set; }
    public string? LastLoginIp { get; set; }
}

public sealed class LogoutResponse
{
    public required string Message { get; set; }
}
