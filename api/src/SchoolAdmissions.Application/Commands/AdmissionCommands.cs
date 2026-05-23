using EventFlow.Commands;
using SchoolAdmissions.Domain.Aggregates;
using SchoolAdmissions.Domain.Identities;
using SchoolAdmissions.Domain.ValueObjects;

namespace SchoolAdmissions.Application.Commands;

// ─────────────────────────────────────────────────────────────────────────────
// Commands represent the explicit intent of the caller.
// Each command targets a specific AdmissionAggregate instance by its ID.
// They carry only the data required to execute the corresponding aggregate method.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Initiates a brand-new admission application.
/// EventFlow will create (or load) the aggregate identified by <see cref="AdmissionId"/>.
/// </summary>
public sealed class StartAdmissionCommand(
    AdmissionId aggregateId,
    KidDetails KidDetails,
    string AcademicYear
) : Command<AdmissionAggregate, AdmissionId>(aggregateId)
{
    public KidDetails KidDetails { get; } = KidDetails;
    public string AcademicYear { get; } = AcademicYear;
}

/// <summary>
/// Adds a guardian's contact information to an existing application.
/// </summary>
public sealed class AddGuardianCommand(
    AdmissionId aggregateId,
    GuardianContact Guardian
) : Command<AdmissionAggregate, AdmissionId>(aggregateId)
{
    public GuardianContact Guardian { get; } = Guardian;
}

/// <summary>
/// Formally submits the application for school review.
/// Validates that a primary guardian is present (enforced in the aggregate).
/// </summary>
public sealed class SubmitAdmissionCommand(
    AdmissionId aggregateId
) : Command<AdmissionAggregate, AdmissionId>(aggregateId);

/// <summary>
/// Moves the application into active review by an admissions officer.
/// </summary>
public sealed class StartReviewCommand(
    AdmissionId aggregateId,
    string OfficerId
) : Command<AdmissionAggregate, AdmissionId>(aggregateId)
{
    public string OfficerId { get; } = OfficerId;
}

/// <summary>
/// Approves the admission application. Terminal command.
/// </summary>
public sealed class ApproveAdmissionCommand(
    AdmissionId aggregateId,
    string OfficerId,
    string? Remarks = null
) : Command<AdmissionAggregate, AdmissionId>(aggregateId)
{
    public string OfficerId { get; } = OfficerId;
    public string? Remarks { get; } = Remarks;
}

/// <summary>
/// Rejects the admission application. Terminal command.
/// </summary>
public sealed class RejectAdmissionCommand(
    AdmissionId aggregateId,
    string OfficerId,
    string RejectionReason
) : Command<AdmissionAggregate, AdmissionId>(aggregateId)
{
    public string OfficerId { get; } = OfficerId;
    public string RejectionReason { get; } = RejectionReason;
}
