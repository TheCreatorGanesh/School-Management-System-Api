using System.ComponentModel.DataAnnotations;

namespace SchoolAdmissions.Core.DTOs.Admission;

/// <summary>Request to approve an admission.</summary>
/// <param name="OfficerId">Unique identifier of the approving officer (2+ characters). Example: "ADO-2024-001"</param>
/// <param name="Remarks">Optional remarks or notes from the officer (max 500 characters). Example: "All documents verified. Student meets all admission criteria."</param>
/// <example>
/// {
///     "officerId": "ADO-2024-001",
///     "remarks": "All documents verified. Student meets all admission criteria."
/// }
/// </example>
public sealed record ApproveAdmissionRequest(
    [Required, MinLength(2)]
    string OfficerId,

    [MaxLength(500)]
    string? Remarks
);