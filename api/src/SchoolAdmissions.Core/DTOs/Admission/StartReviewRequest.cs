using System.ComponentModel.DataAnnotations;

namespace SchoolAdmissions.Core.DTOs.Admission;

/// <summary>Request to start the review process for an admission.</summary>
public sealed record StartReviewRequest
{
    /// <summary>Unique identifier of the admissions officer (2+ characters).</summary>
    /// <example>ADO-2024-001</example>
    [Required, MinLength(2)]
    public required string OfficerId { get; init; }
}
