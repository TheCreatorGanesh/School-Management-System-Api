using System.ComponentModel.DataAnnotations;

namespace SchoolAdmissions.Core.DTOs.Admission;

// <summary>Request to start a new admission for a student.</summary>
/// <example>
/// {
///     "kidFullName": "James William Cooper",
///     "dateOfBirth": "2016-08-15T00:00:00Z",
///     "grade": "8",
///     "academicYear": "2024-2025"
/// }
/// </example>
public sealed record StartAdmissionRequest
{
    /// <summary>
    /// Full name of the student (2-100 characters).
    /// </summary>
    /// <example>James William Cooper</example>
    [Required, MinLength(2), MaxLength(100)]
    public string KidFullName { get; init; } = null!;

    /// <summary>
    /// Date of birth of the student (ISO 8601).
    /// </summary>
    /// <example>2016-08-15T00:00:00Z</example>
    [Required]
    public DateTime DateOfBirth { get; init; }

    /// <summary>
    /// Grade level or class (1-20 characters, e.g., "8", "10", "Pre-K").
    /// </summary>
    /// <example>8</example>
    [Required, MinLength(1), MaxLength(20)]
    public string Grade { get; init; } = null!;

    /// <summary>
    /// Academic year in YYYY-YYYY format.
    /// </summary>
    /// <example>2024-2025</example>
    [Required, RegularExpression(@"^\d{4}-\d{4}$", ErrorMessage = "Academic year must follow the pattern YYYY-YYYY, e.g. 2024-2025.")]
    public string AcademicYear { get; init; } = null!;
}
