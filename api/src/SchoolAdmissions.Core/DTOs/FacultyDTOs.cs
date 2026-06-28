using System.ComponentModel.DataAnnotations;

namespace SchoolAdmissions.Core.DTOs;

public sealed class FacultyOnboardingRequest
{
    [Required]
    public required string TeacherName { get; set; }

    [Required]
    public required string TeacherRole { get; set; }

    [Required]
    public required string TeacherDept { get; set; }

    [Required]
    [EmailAddress]
    public required string TeacherEmail { get; set; }

    public string? ContactNumber { get; set; }
    public string? ProfessionalBio { get; set; }
    public string? PhotoUrl { get; set; }
}

public sealed class FacultyOnboardingResponse
{
    public required string StaffId { get; set; }
    public required string OnboardingStatus { get; set; }
    public DateTimeOffset OnboardedAt { get; set; }
}
