namespace SchoolAdmissions.Core.DTOs.Admission;

public sealed record StartReviewResponse
{
    /// <summary>The unique identifier for the admission.</summary>
    /// <example>ADM-001</example>
    public required string AdmissionId { get; init; }
    
    /// <summary>The current status of the admission.</summary>
    /// <example>InReview</example>
    public required string Status { get; init; }
    
    /// <summary>The identifier of the reviewing officer.</summary>
    /// <example>OFF-123</example>
    public required string OfficerId { get; init; }
    
    /// <summary>A message describing the result of the review start operation.</summary>
    /// <example>Review started successfully</example>
    public required string Message { get; init; }
}
