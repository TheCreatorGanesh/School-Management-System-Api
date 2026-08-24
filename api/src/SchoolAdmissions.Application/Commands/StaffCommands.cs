using EventFlow.Commands;
using SchoolAdmissions.Core.Aggregates;
using SchoolAdmissions.Core.Identities;

namespace SchoolAdmissions.Application.Commands;

public sealed class CreateStaffCommand(
    StaffId aggregateId,
    string employeeId,
    string username,
    string adminName,
    string adminEmail,
    string adminRole,
    string adminPhone,
    string adminDept,
    bool twoFactorEnabled,
    string lastPasswordReset,
    bool emailAlerts = true,
    bool systemMessages = true,
    bool weeklySummary = false,
    string? professionalBio = null,
    string? photoUrl = null,
    string status = "Active",
    DateTimeOffset? onboardedAt = null
) : Command<StaffAggregate, StaffId>(aggregateId)
{
    public string EmployeeId { get; } = employeeId;
    public string Username { get; } = username;
    public string AdminName { get; } = adminName;
    public string AdminEmail { get; } = adminEmail;
    public string AdminRole { get; } = adminRole;
    public string AdminPhone { get; } = adminPhone;
    public string AdminDept { get; } = adminDept;
    public bool TwoFactorEnabled { get; } = twoFactorEnabled;
    public string LastPasswordReset { get; } = lastPasswordReset;
    public bool EmailAlerts { get; } = emailAlerts;
    public bool SystemMessages { get; } = systemMessages;
    public bool WeeklySummary { get; } = weeklySummary;
    public string? ProfessionalBio { get; } = professionalBio;
    public string? PhotoUrl { get; } = photoUrl;
    public string Status { get; } = status;
    public DateTimeOffset OnboardedAt { get; } = onboardedAt ?? DateTimeOffset.UtcNow;
}

public sealed class UpdateStaffProfileCommand(
    StaffId aggregateId,
    string adminName,
    string adminEmail,
    string adminRole,
    string adminPhone,
    string adminDept
) : Command<StaffAggregate, StaffId>(aggregateId)
{
    public string AdminName { get; } = adminName;
    public string AdminEmail { get; } = adminEmail;
    public string AdminRole { get; } = adminRole;
    public string AdminPhone { get; } = adminPhone;
    public string AdminDept { get; } = adminDept;
}

public sealed class UpdateStaffNotificationsCommand(
    StaffId aggregateId,
    bool emailAlerts,
    bool systemMessages,
    bool weeklySummary
) : Command<StaffAggregate, StaffId>(aggregateId)
{
    public bool EmailAlerts { get; } = emailAlerts;
    public bool SystemMessages { get; } = systemMessages;
    public bool WeeklySummary { get; } = weeklySummary;
}

public sealed class ChangePasswordCommand(
    StaffId aggregateId,
    string lastPasswordReset
) : Command<StaffAggregate, StaffId>(aggregateId)
{
    public string LastPasswordReset { get; } = lastPasswordReset;
}

public sealed class RecordStaffLoginCommand(
    StaffId aggregateId,
    DateTimeOffset loginTime,
    string loginIp
) : Command<StaffAggregate, StaffId>(aggregateId)
{
    public DateTimeOffset LoginTime { get; } = loginTime;
    public string LoginIp { get; } = loginIp;
}


