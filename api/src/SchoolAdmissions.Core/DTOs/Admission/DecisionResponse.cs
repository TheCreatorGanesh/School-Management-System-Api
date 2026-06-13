namespace SchoolAdmissions.Core.DTOs.Admission;
/// <summary>
/// Response returned when a decision is made on an admission.
/// </summary>
public sealed record DecisionResponse
{
    /// <summary>The unique identifier of the admission.</summary>
    /// <example>"ADM-2026-0001"</example>
    public string AdmissionId { get; init; } = default!;

    /// <summary>Current status after the decision (e.g. Approved, Rejected, PendingReview).</summary>
    /// <example>"Approved"</example>
    public string Status { get; init; } = default!;

    /// <summary>Identifier of the officer who made the decision.</summary>
    /// <example>"OFF-123"</example>
    public string OfficerId { get; init; } = default!;

    /// <summary>Optional remarks provided by the officer.</summary>
    /// <example>"All documents verified"</example>
    public string? Remarks { get; init; }

    /// <summary>Timestamp when the decision was made.</summary>
    /// <example>2026-06-13T12:00:00+00:00</example>
    public DateTimeOffset DecidedAt { get; init; }

    /// <summary>Human-readable message describing the outcome.</summary>
    /// <example>"Admission approved successfully"</example>
    public string Message { get; init; } = default!;

}
