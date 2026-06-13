namespace SchoolAdmissions.Core.ValueObjects;

/// <summary>Represents the sequential lifecycle state of an admission application.</summary>
/// <example>Transitions are strictly enforced by the aggregate: Draft → Submitted → UnderReview → Approved|Rejected </example>
public enum ApplicationStatus
{
    Draft = 0,
    Submitted = 1,
    UnderReview = 2,
    Approved = 3,
    Rejected = 4
}
