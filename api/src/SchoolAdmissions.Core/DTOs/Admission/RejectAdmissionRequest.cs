using System.ComponentModel.DataAnnotations;

namespace SchoolAdmissions.Core.DTOs.Admission;

/// <summary>Request to reject an admission with reason.</summary>
/// <param name="OfficerId">Unique identifier of the rejecting officer (2+ characters). Example: "ADO-2024-001"</param>
/// <param name="RejectionReason">Reason for rejection (5-1000 characters). Example: "Student does not meet the minimum academic requirements for the requested grade level."</param>
/// <example>
/// {
///     "officerId": "ADO-2024-001",
///     "rejectionReason": "Student does not meet the minimum academic requirements for the requested grade level."
/// }
/// </example>
public sealed record RejectAdmissionRequest(
    [Required, MinLength(2)]
    string OfficerId,

    [Required, MinLength(5), MaxLength(1000)]
    string RejectionReason
);