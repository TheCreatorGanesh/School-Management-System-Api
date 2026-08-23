using System.ComponentModel.DataAnnotations;

namespace SchoolAdmissions.Core.DTOs.Admission;

/// <summary>
/// Data transfer object representing a request to register a new student.
/// </summary>
public sealed class StudentRegistrationRequest
{
    /// <summary>
    /// The full name of the student.
    /// </summary>
    /// <example>James William Cooper</example>
    [Required]
    public required string StudentName { get; set; }

    /// <summary>
    /// The date of birth of the student.
    /// </summary>
    /// <example>2016-08-15T00:00:00Z</example>
    [Required]
    public required DateTime StudentDob { get; set; }

    /// <summary>
    /// The gender of the student (e.g. Male, Female, Non-Binary).
    /// </summary>
    /// <example>Male</example>
    [Required]
    public required string StudentGender { get; set; }

    /// <summary>
    /// The grade level requested for enrollment.
    /// </summary>
    /// <example>8</example>
    [Required]
    public required string StudentGrade { get; set; }

    /// <summary>
    /// The full name of the primary parent or guardian.
    /// </summary>
    /// <example>Jane Marie Johnson</example>
    [Required]
    public required string ParentName { get; set; }

    /// <summary>
    /// The relationship of the parent/guardian to the student.
    /// </summary>
    /// <example>Mother</example>
    [Required]
    public required string ParentRelation { get; set; }

    /// <summary>
    /// The contact phone number of the parent/guardian.
    /// </summary>
    /// <example>+1-555-123-4567</example>
    [Required]
    public required string ParentPhone { get; set; }

    /// <summary>
    /// The email address of the parent/guardian.
    /// </summary>
    /// <example>jane.johnson@example.com</example>
    [Required]
    [EmailAddress]
    public required string ParentEmail { get; set; }

    /// <summary>
    /// The name of the previous school attended, if any.
    /// </summary>
    /// <example>Lincoln Middle School</example>
    public string? PrevSchool { get; set; }

    /// <summary>
    /// The previous GPA or academic score of the student.
    /// </summary>
    /// <example>3.8</example>
    public float? PrevGpa { get; set; }

    /// <summary>
    /// The academic year of the previous enrollment.
    /// </summary>
    /// <example>2025-2026</example>
    public string? PrevYear { get; set; }
}

/// <summary>
/// Data transfer object representing the response after submitting a student registration.
/// </summary>
public sealed class StudentRegistrationResponse
{
    /// <summary>
    /// The unique registration/admission application identifier.
    /// </summary>
    /// <example>550e8400-e29b-41d4-a716-446655440000</example>
    public required Guid RegistrationId { get; set; }

    /// <summary>
    /// The initial status of the registration.
    /// </summary>
    /// <example>Pending Review</example>
    public required string Status { get; set; }

    /// <summary>
    /// The date and time when the registration was submitted.
    /// </summary>
    /// <example>2026-06-28T15:22:33Z</example>
    public DateTimeOffset RegistrationDate { get; set; }

    /// <summary>
    /// The generated student identifier, if available.
    /// </summary>
    /// <example>STU-2026-9284</example>
    public string? StudentId { get; set; }
}
