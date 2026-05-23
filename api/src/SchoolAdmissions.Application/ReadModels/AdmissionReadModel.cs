using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using EventFlow.Aggregates;
using EventFlow.PostgreSql.ReadStores;
using EventFlow.PostgreSql.ReadStores.Attributes;
using EventFlow.ReadStores;
using SchoolAdmissions.Domain.Aggregates;
using SchoolAdmissions.Domain.Events;
using SchoolAdmissions.Domain.Identities;
using SchoolAdmissions.Domain.ValueObjects;

namespace SchoolAdmissions.Application.ReadModels;

/// <summary>
/// A flattened, read-optimized projection of an admission application.
/// Persisted in PostgreSQL <c>admission</c> — one row per application.
/// </summary>
[Table("admission")]
public sealed class AdmissionReadModel
    : PostgreSqlReadModel,
      IReadModel,
      IAmReadModelFor<AdmissionAggregate, AdmissionId, AdmissionApplicationStarted>,
      IAmReadModelFor<AdmissionAggregate, AdmissionId, GuardianDetailsAdded>,
      IAmReadModelFor<AdmissionAggregate, AdmissionId, AdmissionApplicationSubmitted>,
      IAmReadModelFor<AdmissionAggregate, AdmissionId, AdmissionApplicationUnderReview>,
      IAmReadModelFor<AdmissionAggregate, AdmissionId, AdmissionApplicationApproved>,
      IAmReadModelFor<AdmissionAggregate, AdmissionId, AdmissionApplicationRejected>
{
    private static readonly JsonSerializerOptions GuardianJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private List<GuardianSummary>? _guardians;

    // ─── Projection identity ──────────────────────────────────────────────────
    public string AdmissionId { get; set; } = string.Empty;

    // ─── Kid fields ───────────────────────────────────────────────────────────
    public string KidFullName { get; set; } = string.Empty;
    public DateTime KidDateOfBirth { get; set; }
    public string Grade { get; set; } = string.Empty;
    public string AcademicYear { get; set; } = string.Empty;

    // ─── Status / lifecycle ───────────────────────────────────────────────────
    public string Status { get; set; } = ApplicationStatus.Draft.ToString();
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public DateTimeOffset? ReviewStartedAt { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }

    // ─── Officers ─────────────────────────────────────────────────────────────
    public string? ReviewingOfficerId { get; set; }
    public string? DecidingOfficerId { get; set; }
    public string? DecisionRemarks { get; set; }

    // ─── Guardians (JSONB column in admission table) ───────────────────────────
    public string GuardiansJson { get; set; } = "[]";

    [PostgreSqlReadModelIgnoreColumn]
    public List<GuardianSummary> Guardians
    {
        get => _guardians ??= DeserializeGuardians(GuardiansJson);
        set
        {
            _guardians = value;
            GuardiansJson = SerializeGuardians(value);
        }
    }

    public void Apply(
        IReadModelContext context,
        IDomainEvent<AdmissionAggregate, AdmissionId, AdmissionApplicationStarted> domainEvent)
    {
        var e = domainEvent.AggregateEvent;
        var id = domainEvent.AggregateIdentity.Value;
        
        AggregateId = id;
        AdmissionId = id;
        KidFullName = e.KidDetails.FullName;
        KidDateOfBirth = e.KidDetails.DateOfBirth;
        Grade = e.KidDetails.Grade;
        AcademicYear = e.AcademicYear;
        Status = ApplicationStatus.Draft.ToString();
        StartedAt = e.StartedAt;
        Guardians = [];
        StampTimes(isCreate: true);
    }

    public void Apply(
        IReadModelContext context,
        IDomainEvent<AdmissionAggregate, AdmissionId, GuardianDetailsAdded> domainEvent)
    {
        var g = domainEvent.AggregateEvent.Guardian;
        var guardians = new List<GuardianSummary>(Guardians)
        {
            new(g.FullName, g.Relationship, g.PhoneNumber, g.Email, g.IsPrimary)
        };
        Guardians = guardians;
        StampTimes(isCreate: false);
    }

    public void Apply(
        IReadModelContext context,
        IDomainEvent<AdmissionAggregate, AdmissionId, AdmissionApplicationSubmitted> domainEvent)
    {
        Status = ApplicationStatus.Submitted.ToString();
        SubmittedAt = domainEvent.AggregateEvent.SubmittedAt;
        StampTimes(isCreate: false);
    }

    public void Apply(
        IReadModelContext context,
        IDomainEvent<AdmissionAggregate, AdmissionId, AdmissionApplicationUnderReview> domainEvent)
    {
        Status = ApplicationStatus.UnderReview.ToString();
        ReviewingOfficerId = domainEvent.AggregateEvent.ReviewedByOfficerId;
        ReviewStartedAt = domainEvent.AggregateEvent.ReviewStartedAt;
        StampTimes(isCreate: false);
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
        StampTimes(isCreate: false);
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
        StampTimes(isCreate: false);
    }

    private void StampTimes(bool isCreate)
    {
        var now = DateTimeOffset.UtcNow;
        if (isCreate && CreateTime == default)
            CreateTime = now;
        UpdatedTime = now;
    }

    private static string SerializeGuardians(IReadOnlyList<GuardianSummary> guardians) =>
        JsonSerializer.Serialize(guardians, GuardianJsonOptions);

    private static List<GuardianSummary> DeserializeGuardians(string json) =>
        JsonSerializer.Deserialize<List<GuardianSummary>>(json, GuardianJsonOptions) ?? [];
}

/// <summary>Flattened guardian summary safe for read-model serialization.</summary>
public sealed record GuardianSummary(
    string FullName,
    string Relationship,
    string PhoneNumber,
    string Email,
    bool IsPrimary
);
