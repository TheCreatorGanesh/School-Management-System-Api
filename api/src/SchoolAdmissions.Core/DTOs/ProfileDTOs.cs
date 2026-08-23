using System.ComponentModel.DataAnnotations;

namespace SchoolAdmissions.Core.DTOs;

/// <summary>
/// Data transfer object representing a request to update the user profile details.
/// </summary>
public sealed class ProfileUpdateRequest
{
    /// <summary>
    /// The full name of the user.
    /// </summary>
    /// <example>Dr. Elena Rodriguez</example>
    public string? AdminName { get; set; }

    /// <summary>
    /// The email address of the user.
    /// </summary>
    /// <example>e.rodriguez@academic.edu</example>
    [EmailAddress]
    public string? AdminEmail { get; set; }

    /// <summary>
    /// The professional/administrative role of the user.
    /// </summary>
    /// <example>Admissions Officer</example>
    public string? AdminRole { get; set; }

    /// <summary>
    /// The contact phone number of the user.
    /// </summary>
    /// <example>+1 (555) 019-2834</example>
    public string? AdminPhone { get; set; }

    /// <summary>
    /// The department the user belongs to.
    /// </summary>
    /// <example>Admissions &amp; Enrollment</example>
    public string? AdminDept { get; set; }
}

/// <summary>
/// Details of a class assigned to a faculty member.
/// </summary>
public sealed class AssignedClass
{
    /// <summary>
    /// The unique identifier of the assigned class.
    /// </summary>
    /// <example>550e8400-e29b-41d4-a716-446655440000</example>
    public Guid ClassId { get; set; }

    /// <summary>
    /// The name of the class.
    /// </summary>
    /// <example>AP Calculus BC</example>
    public required string ClassName { get; set; }

    /// <summary>
    /// The number of students currently enrolled in the class.
    /// </summary>
    /// <example>24</example>
    public int StudentCount { get; set; }

    /// <summary>
    /// The daily schedule time of the class.
    /// </summary>
    /// <example>09:00 AM - 10:30 AM</example>
    public required string ScheduleTime { get; set; }

    /// <summary>
    /// The room number or location where the class is held.
    /// </summary>
    /// <example>Room 304</example>
    public required string Room { get; set; }

    /// <summary>
    /// The days of the week the class is scheduled (e.g. Mon, Wed, Fri).
    /// </summary>
    /// <example>Mon, Wed, Fri</example>
    public required string ScheduleDays { get; set; }
}

/// <summary>
/// Data transfer object representing a request to assign a class to a staff member.
/// </summary>
public sealed class RequestClassAssignmentRequest
{
    /// <summary>
    /// The name of the class to request.
    /// </summary>
    /// <example>AP Calculus BC</example>
    [Required]
    public required string ClassName { get; set; }

    /// <summary>
    /// The requested room number or location.
    /// </summary>
    /// <example>Room 304</example>
    [Required]
    public required string Room { get; set; }

    /// <summary>
    /// The requested days of the week for the class.
    /// </summary>
    /// <example>Mon, Wed, Fri</example>
    [Required]
    public required string ScheduleDays { get; set; }

    /// <summary>
    /// The requested time slot for the class.
    /// </summary>
    /// <example>09:00 AM - 10:30 AM</example>
    [Required]
    public required string ScheduleTime { get; set; }
}

/// <summary>
/// Data transfer object representing the response to a class assignment request.
/// </summary>
public sealed class RequestClassAssignmentResponse
{
    /// <summary>
    /// The unique identifier for the class assignment request.
    /// </summary>
    /// <example>550e8400-e29b-41d4-a716-446655440000</example>
    public Guid RequestId { get; set; }

    /// <summary>
    /// The status of the class assignment request.
    /// </summary>
    /// <example>Pending</example>
    public required string Status { get; set; }
}

/// <summary>
/// Notification preferences settings for a staff member.
/// </summary>
public sealed class NotificationSettings
{
    /// <summary>
    /// Indicates whether email alerts are enabled.
    /// </summary>
    /// <example>true</example>
    public bool EmailAlerts { get; set; }

    /// <summary>
    /// Indicates whether system messages / in-app notifications are enabled.
    /// </summary>
    /// <example>true</example>
    public bool SystemMessages { get; set; }

    /// <summary>
    /// Indicates whether a weekly digest/summary is enabled.
    /// </summary>
    /// <example>false</example>
    public bool WeeklySummary { get; set; }
}
