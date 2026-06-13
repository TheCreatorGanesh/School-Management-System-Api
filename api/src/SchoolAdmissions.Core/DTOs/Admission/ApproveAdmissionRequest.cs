using System.ComponentModel.DataAnnotations;

namespace SchoolAdmissions.Core.DTOs.Admission;

/// <summary>Request to approve an admission.</summary>
/// <example>
/// {
///     "officerId": "ADO-2024-001",
///     "remarks": "All documents verified. Student meets all admission criteria."
/// }
/// </example>
public sealed record ApproveAdmissionRequest
{
    /// <summary>Unique identifier of the approving officer (2+ characters).</summary>
    /// <example>ADO-2024-001</example>
    [Required, MinLength(2)]
    public required string OfficerId { get; init; }

    /// <summary>Optional remarks or notes from the officer (max 500 characters).</summary>
    /// <example>All documents verified. Student meets all admission criteria.</example>
    [MaxLength(500)]
    public string? Remarks { get; init; }
}
