using System.ComponentModel.DataAnnotations;

namespace SchoolAdmissions.Core.DTOs.Admission;

/// <summary>Request to reject an admission with reason.</summary>
/// <example>
/// {
///     "officerId": "ADO-2024-001",
///     "rejectionReason": "Student does not meet the minimum academic requirements for the requested grade level."
/// }
/// </example>
public sealed record RejectAdmissionRequest
{
    /// <summary>Unique identifier of the rejecting officer (2+ characters).</summary>
    /// <example>ADO-2024-001</example>
    [Required, MinLength(2)]
    public required string OfficerId { get; init; }

    /// <summary>Reason for rejection (5-1000 characters).</summary>
    /// <example>Student does not meet the minimum academic requirements for the requested grade level.</example>
    [Required, MinLength(5), MaxLength(1000)]
    public required string RejectionReason { get; init; }
}
