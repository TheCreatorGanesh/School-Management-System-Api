using System.ComponentModel.DataAnnotations;

namespace SchoolAdmissions.Core.DTOs.Admission;

/// <summary>Request to add a guardian to an admission.</summary>
/// <example>
/// {
///     "fullName": "Jane Marie Johnson",
///     "relationship": "Mother",
///     "phoneNumber": "+1-555-123-4567",
///     "email": "jane.johnson@example.com",
///     "isPrimary": true
/// }
/// </example>
public sealed record AddGuardianRequest
{
    /// <summary>Full name of the guardian (2-100 characters).</summary>
    /// <example>Jane Marie Johnson</example>
    [Required, MinLength(2), MaxLength(100)]
    public required string FullName { get; init; }

    /// <summary>Relationship to the student (max 50 characters).</summary>
    /// <example>Mother</example>
    [Required, MaxLength(50)]
    public required string Relationship { get; init; }

    /// <summary>Phone number in international format.</summary>
    /// <example>+1-555-123-4567</example>
    [Required, Phone]
    public required string PhoneNumber { get; init; }

    /// <summary>Email address of the guardian.</summary>
    /// <example>jane.johnson@example.com</example>
    [Required, EmailAddress]
    public required string Email { get; init; }

    /// <summary>Indicates if this is the primary guardian contact.</summary>
    /// <example>true</example>
    public bool IsPrimary { get; init; }
}
