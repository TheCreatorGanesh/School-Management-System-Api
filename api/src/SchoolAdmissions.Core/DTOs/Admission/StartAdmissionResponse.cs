namespace SchoolAdmissions.Core.DTOs.Admission;

public sealed record StartAdmissionResponse
{
    /// <summary>The unique identifier for the admission.</summary>
    /// <example>550e8400-e29b-41d4-a716-446655440000</example>
    public required string AdmissionId { get; set; }

    /// <summary>The full name of the student.</summary>
    /// <example>John Doe</example>
    public required string KidFullName { get; set; }

    /// <summary>The current status of the admission process.</summary>
    /// <example>Started</example>
    public required string Status { get; set; }

    /// <summary>The date and time when the admission was started.</summary>
    /// <example>2026-06-13T10:30:00Z</example>
    public required DateTimeOffset StartedAt { get; set; }
}
