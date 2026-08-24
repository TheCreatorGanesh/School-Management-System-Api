namespace SchoolAdmissions.Core.DTOs.Admission;

/// <summary>Response after adding a guardian to an admission.</summary>
/// <remarks>
/// {
///     "admissionId": "ADM-2024-0001",
///     "guardianFullName": "John Michael Doe",
///     "isPrimary": true,
///     "message": "Guardian added successfully"
/// }
/// </remarks>
public sealed record AddGuardianResponse
{
    /// <summary>Admission identifier.</summary>
    /// <example>ADM-2024-0001</example>
    public string AdmissionId { get; init; } = null!;

    /// <summary>Full name of the added guardian.</summary>
    /// <example>Jane Marie Johnson</example>
    public string GuardianFullName { get; init; } = null!;

    /// <summary>Indicates if this guardian is the primary contact.</summary>
    /// <example>true</example>
    public bool IsPrimary { get; init; }

    /// <summary>Operation message.</summary>
    /// <example>Guardian added successfully</example>
    public string Message { get; init; } = null!;
}
