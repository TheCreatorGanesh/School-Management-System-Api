using System.ComponentModel.DataAnnotations;

namespace SchoolAdmissions.Core.DTOs.Admission;

/// <summary>Request to add a guardian to an admission.</summary>
/// <param name="FullName">Full name of the guardian (2-100 characters). Example: "Jane Marie Johnson"</param>
/// <param name="Relationship">Relationship to the student (max 50 characters). Example: "Mother"</param>
/// <param name="PhoneNumber">Phone number in international format. Example: "+1-555-123-4567"</param>
/// <param name="Email">Email address of the guardian. Example: "jane.johnson@example.com"</param>
/// <param name="IsPrimary">Indicates if this is the primary guardian contact. Example: true</param>
/// <example>
/// {
///     "fullName": "Jane Marie Johnson",
///     "relationship": "Mother",
///     "phoneNumber": "+1-555-123-4567",
///     "email": "jane.johnson@example.com",
///     "isPrimary": true
/// }
/// </example>
public sealed record AddGuardianRequest(
    [Required, MinLength(2), MaxLength(100)]
    string FullName,

    [Required, MaxLength(50)]
    string Relationship,

    [Required, Phone]
    string PhoneNumber,

    [Required, EmailAddress]
    string Email,

    bool IsPrimary
);