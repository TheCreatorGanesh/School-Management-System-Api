using System.ComponentModel.DataAnnotations;

namespace SchoolAdmissions.Core.DTOs.Admission;

public sealed class StudentRegistrationRequest
{
    [Required]
    public required string StudentName { get; set; }

    [Required]
    public required DateTime StudentDob { get; set; }

    [Required]
    public required string StudentGender { get; set; } // Male, Female, Non-Binary

    [Required]
    public required string StudentGrade { get; set; } // "9", "10", "11", "12"

    [Required]
    public required string ParentName { get; set; }

    [Required]
    public required string ParentRelation { get; set; }

    [Required]
    public required string ParentPhone { get; set; }

    [Required]
    [EmailAddress]
    public required string ParentEmail { get; set; }

    public string? PrevSchool { get; set; }
    public float? PrevGpa { get; set; }
    public string? PrevYear { get; set; }
}

public sealed class StudentRegistrationResponse
{
    public required Guid RegistrationId { get; set; }
    public required string Status { get; set; } // Pending Review, Approved, Rejected
    public DateTimeOffset RegistrationDate { get; set; }
    public string? StudentId { get; set; }
}
