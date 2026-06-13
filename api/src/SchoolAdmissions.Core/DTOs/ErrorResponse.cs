namespace SchoolAdmissions.Core.DTOs;

public sealed record ErrorResponse
{
    /// <summary>Error type or code</summary>
    /// <example>"Validation Error"</example>
    public required string Error { get; init; }

    /// <summary>Detailed error message</summary>
    /// <example>"The provided email format is invalid"</example>
    public required string Detail { get; init; }

    /// <summary>Request trace identifier</summary>
    /// <example>"0HN7G4D5P6R2S:00000001"</example>
    public required string TraceId { get; init; }
}
