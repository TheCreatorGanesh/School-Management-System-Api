using EventFlow.Aggregates;
using EventFlow.ReadStores;
using SchoolAdmissions.Domain.Aggregates;
using SchoolAdmissions.Domain.Events;
using SchoolAdmissions.Domain.Identities;
using SchoolAdmissions.Domain.ValueObjects;

namespace SchoolAdmissions.Application.ReadModels;

/// <summary>
/// A flattened, read-optimized projection of an admission application.
/// EventFlow populates this model by routing each domain event through the
/// corresponding <c>Apply</c> overload after each successful command execution.
///
/// This model lives in an in-memory dictionary by default.
/// Swap <c>UseInMemoryReadStoreFor</c> → <c>UsePostgreSqlReadModel</c> in
/// <c>EventFlowRegistrationExtensions</c> for persistent production reads.
/// </summary>
public sealed class AdmissionReadModel
    : IReadModel,
      IAmReadModelFor<AdmissionAggregate, AdmissionId, AdmissionApplicationStarted>,
      IAmReadModelFor<AdmissionAggregate, AdmissionId, GuardianDetailsAdded>,
      IAmReadModelFor<AdmissionAggregate, AdmissionId, AdmissionApplicationSubmitted>,
      IAmReadModelFor<AdmissionAggregate, AdmissionId, AdmissionApplicationUnderReview>,
      IAmReadModelFor<AdmissionAggregate, AdmissionId, AdmissionApplicationApproved>,
      IAmReadModelFor<AdmissionAggregate, AdmissionId, AdmissionApplicationRejected>
{
    // ─── Projection identity ──────────────────────────────────────────────────
    public string AdmissionId { get; private set; } = string.Empty;

    // ─── Kid fields ───────────────────────────────────────────────────────────
    public string KidFullName { get; private set; } = string.Empty;
    public DateOnly KidDateOfBirth { get; private set; }
    public string Grade { get; private set; } = string.Empty;
    public string AcademicYear { get; private set; } = string.Empty;

    // ─── Status / lifecycle ───────────────────────────────────────────────────
    public string Status { get; private set; } = ApplicationStatus.Draft.ToString();
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset? SubmittedAt { get; private set; }
    public DateTimeOffset? ReviewStartedAt { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }

    // ─── Officers ─────────────────────────────────────────────────────────────
    public string? ReviewingOfficerId { get; private set; }
    public string? DecidingOfficerId { get; private set; }
    public string? DecisionRemarks { get; private set; }

    // ─── Guardians ────────────────────────────────────────────────────────────
    public List<GuardianSummary> Guardians { get; private set; } = [];

    // ─────────────────────────────────────────────────────────────────────────
    // IAmReadModelFor Apply overloads — EventFlow calls these in order for each
    // event in the aggregate's history during read-model rebuilding.
    // ─────────────────────────────────────────────────────────────────────────

    public void Apply(
        IReadModelContext context,
        IDomainEvent<AdmissionAggregate, AdmissionId, AdmissionApplicationStarted> domainEvent)
    {
        var e = domainEvent.AggregateEvent;
        AdmissionId = domainEvent.AggregateIdentity.Value;
        KidFullName = e.KidDetails.FullName;
        KidDateOfBirth = e.KidDetails.DateOfBirth;
        Grade = e.KidDetails.Grade;
        AcademicYear = e.AcademicYear;
        Status = ApplicationStatus.Draft.ToString();
        StartedAt = e.StartedAt;
    }

    public void Apply(
        IReadModelContext context,
        IDomainEvent<AdmissionAggregate, AdmissionId, GuardianDetailsAdded> domainEvent)
    {
        var g = domainEvent.AggregateEvent.Guardian;
        Guardians.Add(new GuardianSummary(
            g.FullName, g.Relationship, g.PhoneNumber, g.Email, g.IsPrimary));
    }

    public void Apply(
        IReadModelContext context,
        IDomainEvent<AdmissionAggregate, AdmissionId, AdmissionApplicationSubmitted> domainEvent)
    {
        Status = ApplicationStatus.Submitted.ToString();
        SubmittedAt = domainEvent.AggregateEvent.SubmittedAt;
    }

    public void Apply(
        IReadModelContext context,
        IDomainEvent<AdmissionAggregate, AdmissionId, AdmissionApplicationUnderReview> domainEvent)
    {
        Status = ApplicationStatus.UnderReview.ToString();
        ReviewingOfficerId = domainEvent.AggregateEvent.ReviewedByOfficerId;
        ReviewStartedAt = domainEvent.AggregateEvent.ReviewStartedAt;
    }

    public void Apply(
        IReadModelContext context,
        IDomainEvent<AdmissionAggregate, AdmissionId, AdmissionApplicationApproved> domainEvent)
    {
        var e = domainEvent.AggregateEvent;
        Status = ApplicationStatus.Approved.ToString();
        DecidingOfficerId = e.ApprovedByOfficerId;
        DecisionRemarks = e.Remarks;
        DecidedAt = e.ApprovedAt;
    }

    public void Apply(
        IReadModelContext context,
        IDomainEvent<AdmissionAggregate, AdmissionId, AdmissionApplicationRejected> domainEvent)
    {
        var e = domainEvent.AggregateEvent;
        Status = ApplicationStatus.Rejected.ToString();
        DecidingOfficerId = e.RejectedByOfficerId;
        DecisionRemarks = e.RejectionReason;
        DecidedAt = e.RejectedAt;
    }
}

/// <summary>Flattened guardian summary safe for read-model serialization.</summary>
public sealed record GuardianSummary(
    string FullName,
    string Relationship,
    string PhoneNumber,
    string Email,
    bool IsPrimary
);
