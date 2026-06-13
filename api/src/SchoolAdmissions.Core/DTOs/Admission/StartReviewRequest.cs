using System.ComponentModel.DataAnnotations;

namespace SchoolAdmissions.Core.DTOs.Admission;

/// <summary>Request to start the review process for an admission.</summary>
/// <param name="OfficerId">Unique identifier of the admissions officer (2+ characters). Example: "ADO-2024-001"</param>
/// <example>
/// {
///     "officerId": "ADO-2024-001"
/// }
/// </example>
public sealed record StartReviewRequest(
    [Required, MinLength(2)]
    string OfficerId
);