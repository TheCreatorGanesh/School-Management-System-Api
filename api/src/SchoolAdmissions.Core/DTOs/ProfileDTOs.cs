using System.ComponentModel.DataAnnotations;

namespace SchoolAdmissions.Core.DTOs;

public sealed class ProfileUpdateRequest
{
    public string? AdminName { get; set; }
    [EmailAddress]
    public string? AdminEmail { get; set; }
    public string? AdminRole { get; set; }
    public string? AdminPhone { get; set; }
    public string? AdminDept { get; set; }
}

public sealed class AssignedClass
{
    public Guid ClassId { get; set; }
    public required string ClassName { get; set; }
    public int StudentCount { get; set; }
    public required string ScheduleTime { get; set; }
    public required string Room { get; set; }
    public required string ScheduleDays { get; set; }
}

public sealed class RequestClassAssignmentRequest
{
    [Required]
    public required string ClassName { get; set; }

    [Required]
    public required string Room { get; set; }

    [Required]
    public required string ScheduleDays { get; set; }

    [Required]
    public required string ScheduleTime { get; set; }
}

public sealed class RequestClassAssignmentResponse
{
    public Guid RequestId { get; set; }
    public required string Status { get; set; }
}

public sealed class NotificationSettings
{
    public bool EmailAlerts { get; set; }
    public bool SystemMessages { get; set; }
    public bool WeeklySummary { get; set; }
}
