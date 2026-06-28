using System.ComponentModel.DataAnnotations;

namespace SchoolAdmissions.Core.DTOs;

/// <summary>
/// Data transfer object representing a request to onboard a faculty member.
/// </summary>
public sealed class FacultyOnboardingRequest
{
    /// <summary>
    /// The full name of the teacher to onboard.
    /// </summary>
    /// <example>Jane Smith</example>
    [Required]
    public required string TeacherName { get; set; }

    /// <summary>
    /// The professional role or title assigned to the teacher.
    /// </summary>
    /// <example>Mathematics Teacher</example>
    [Required]
    public required string TeacherRole { get; set; }

    /// <summary>
    /// The academic department the teacher belongs to.
    /// </summary>
    /// <example>Science &amp; Mathematics</example>
    [Required]
    public required string TeacherDept { get; set; }

    /// <summary>
    /// The official email address of the teacher.
    /// </summary>
    /// <example>j.smith@academic.edu</example>
    [Required]
    [EmailAddress]
    public required string TeacherEmail { get; set; }

    /// <summary>
    /// Optional contact number of the teacher.
    /// </summary>
    /// <example>+1 (555) 014-9876</example>
    public string? ContactNumber { get; set; }

    /// <summary>
    /// Optional short professional bio of the teacher.
    /// </summary>
    /// <example>Jane Smith has over 10 years of experience teaching high school calculus.</example>
    public string? ProfessionalBio { get; set; }

    /// <summary>
    /// Optional URL of the teacher's profile photo.
    /// </summary>
    /// <example>https://images.academic.edu/photos/jsmith.jpg</example>
    public string? PhotoUrl { get; set; }
}

/// <summary>
/// Data transfer object representing the response after successful faculty onboarding.
/// </summary>
public sealed class FacultyOnboardingResponse
{
    /// <summary>
    /// The generated unique employee ID for the onboarded staff.
    /// </summary>
    /// <example>EDU-2026-8742</example>
    public required string StaffId { get; set; }

    /// <summary>
    /// The initial onboarding status.
    /// </summary>
    /// <example>Active</example>
    public required string OnboardingStatus { get; set; }

    /// <summary>
    /// The timestamp when the faculty member was onboarded.
    /// </summary>
    /// <example>2026-06-28T15:22:33Z</example>
    public DateTimeOffset OnboardedAt { get; set; }
}
