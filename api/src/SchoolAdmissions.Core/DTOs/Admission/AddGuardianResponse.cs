namespace SchoolAdmissions.Core.DTOs.Admission;

/// <summary>Response after adding a guardian to an admission.</summary>
/// <remarks>
/// Contains the admission reference and details of the added guardian.
/// 
/// Example JSON response:
/// {
///     "admissionId": "ADM-2024-0001",
///     "guardianFullName": "John Michael Doe",
///     "isPrimary": true,
///     "message": "Guardian added successfully"
/// }
/// </remarks>
public sealed record AddGuardianResponse
{
    /// <summary>Admission identifier. Example: "ADM-2024-0001".</summary>
    public string AdmissionId { get; init; } = null!;

    /// <summary>Full name of the added guardian. Example: "Jane Marie Johnson".</summary>
    public string GuardianFullName { get; init; } = null!;

    /// <summary>Indicates if this guardian is the primary contact. Example: true.</summary>
    public bool IsPrimary { get; init; }

    /// <summary>Operation message. Example: "Guardian added successfully".</summary>
    public string Message { get; init; } = null!;
}