namespace SchoolAdmissions.Core.DTOs.Admission;
/// <summary>
/// Response returned when a decision is made on an admission.
/// </summary>
public sealed record DecisionResponse
{
    /// <summary>The unique identifier of the admission.</summary>
    /// <example>"ADM-2026-0001"</example>
    public required string AdmissionId { get; init; }

    /// <summary>Current status after the decision (e.g. Approved, Rejected, PendingReview).</summary>
    /// <example>"Approved"</example>
    public required string Status { get; init; }

    /// <summary>Identifier of the officer who made the decision.</summary>
    /// <example>"OFF-123"</example>
    public required string OfficerId { get; init; }

    /// <summary>Optional remarks provided by the officer.</summary>
    /// <example>"All documents verified"</example>
    public string? Remarks { get; init; }

    /// <summary>Timestamp when the decision was made.</summary>
    /// <example>2026-06-13T12:00:00+00:00</example>
    public DateTimeOffset DecidedAt { get; init; }

    /// <summary>Human-readable message describing the outcome.</summary>
    /// <example>"Admission approved successfully"</example>
    public required string Message { get; init; }

}
