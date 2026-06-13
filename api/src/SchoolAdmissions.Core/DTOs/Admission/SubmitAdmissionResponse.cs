namespace SchoolAdmissions.Core.DTOs.Admission;

/// <summary>
/// Represents the response returned after successfully submitting an admission application.
/// </summary>
public sealed record SubmitAdmissionResponse
{
    /// <summary>The unique identifier of the admission application.</summary>
    /// <example>"550e8400-e29b-41d4-a716-446655440000"</example>
    public required string AdmissionId { get; init; }

    /// <summary>The current status of the admission application.</summary>
    /// <example>"Submitted"</example>
    public required string Status { get; init; }

    /// <summary>The date and time when the admission application was submitted.</summary>
    /// <example>2026-06-13T10:30:00+00:00</example>
    public required DateTimeOffset SubmittedAt { get; init; }

    /// <summary>A message describing the result of the submission operation.</summary>
    /// <example>"Admission submitted successfully"</example>
    public required string Message { get; init; }
}
