using EventFlow.Aggregates;
using SchoolAdmissions.Domain.Aggregates;
using SchoolAdmissions.Domain.Identities;
using SchoolAdmissions.Domain.ValueObjects;

namespace SchoolAdmissions.Domain.Events;

// ─────────────────────────────────────────────────────────────────────────────
// All domain events are immutable C# records implementing IAggregateEvent<,>.
// They carry only the data that changed — no mutable state, no infrastructure
// dependencies. Each record is the canonical source-of-truth for a state change.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Emitted when a new admission application is started for a child.
/// Contains the full snapshot of the child's details at application time.
/// </summary>
public sealed record AdmissionApplicationStarted(
    KidDetails KidDetails,
    string AcademicYear,
    DateTimeOffset StartedAt
) : IAggregateEvent<AdmissionAggregate, AdmissionId>;

/// <summary>
/// Emitted when a guardian's contact information is recorded against the application.
/// Multiple guardians may be added; the aggregate tracks them as an ordered list.
/// </summary>
public sealed record GuardianDetailsAdded(
    GuardianContact Guardian,
    DateTimeOffset AddedAt
) : IAggregateEvent<AdmissionAggregate, AdmissionId>;

/// <summary>
/// Emitted when the parent/guardian formally submits the application for school review.
/// At this point all required invariants (age + primary guardian) have been satisfied.
/// </summary>
public sealed record AdmissionApplicationSubmitted(
    DateTimeOffset SubmittedAt
) : IAggregateEvent<AdmissionAggregate, AdmissionId>;

/// <summary>
/// Emitted when the admissions officer moves the application into active review.
/// Transitions status from Submitted → UnderReview.
/// </summary>
public sealed record AdmissionApplicationUnderReview(
    string ReviewedByOfficerId,
    DateTimeOffset ReviewStartedAt
) : IAggregateEvent<AdmissionAggregate, AdmissionId>;

/// <summary>
/// Terminal event — emitted when the admissions committee approves the application.
/// After this event no further state changes are allowed on the aggregate.
/// </summary>
public sealed record AdmissionApplicationApproved(
    string ApprovedByOfficerId,
    string? Remarks,
    DateTimeOffset ApprovedAt
) : IAggregateEvent<AdmissionAggregate, AdmissionId>;

/// <summary>
/// Terminal event — emitted when the admissions committee rejects the application.
/// After this event no further state changes are allowed on the aggregate.
/// </summary>
public sealed record AdmissionApplicationRejected(
    string RejectedByOfficerId,
    string RejectionReason,
    DateTimeOffset RejectedAt
) : IAggregateEvent<AdmissionAggregate, AdmissionId>;
