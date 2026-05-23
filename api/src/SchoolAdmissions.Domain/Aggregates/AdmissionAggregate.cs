using EventFlow.Aggregates;
using EventFlow.Extensions;
using SchoolAdmissions.Domain.Events;
using SchoolAdmissions.Domain.Exceptions;
using SchoolAdmissions.Domain.Identities;
using SchoolAdmissions.Domain.ValueObjects;

namespace SchoolAdmissions.Domain.Aggregates;

/// <summary>
/// The <c>AdmissionAggregate</c> is the core domain object governing the entire
/// lifecycle of a school admission application.
///
/// Design principles followed:
/// ① All public methods are commands that validate invariants BEFORE emitting events.
/// ② State is ONLY mutated through the <c>Apply</c> family of methods — never directly.
/// ③ The aggregate carries zero infrastructure dependencies; it is persistence-agnostic.
/// ④ EventFlow rehydrates state by replaying all past events through the Apply methods,
///    so they must be pure (no side-effects, no I/O).
/// </summary>
public sealed class AdmissionAggregate
    : AggregateRoot<AdmissionAggregate, AdmissionId>,
      IEmit<AdmissionApplicationStarted>,
      IEmit<GuardianDetailsAdded>,
      IEmit<AdmissionApplicationSubmitted>,
      IEmit<AdmissionApplicationUnderReview>,
      IEmit<AdmissionApplicationApproved>,
      IEmit<AdmissionApplicationRejected>
{
    // ─── Internal state (populated exclusively by Apply methods) ─────────────

    private KidDetails? _kidDetails;
    private string? _academicYear;
    private ApplicationStatus _status = ApplicationStatus.Draft;
    private readonly List<GuardianContact> _guardians = [];
    private bool _isStarted;

    // ─── Constructor (required by EventFlow) ─────────────────────────────────

    public AdmissionAggregate(AdmissionId id) : base(id) { }

    // ─────────────────────────────────────────────────────────────────────────
    // Command methods — enforce invariants, then Emit events
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Starts a new admission application for a child.
    /// Invariant: can only be called once (idempotency guard).
    /// Invariant: child must be between 3–18 years old (enforced inside <see cref="KidDetails.Create"/>).
    /// </summary>
    public void StartApplication(KidDetails kidDetails, string academicYear)
    {
        // Guard: prevent double-initialization
        if (_isStarted)
            throw new InvalidStateTransitionException(
                Id.Value, _status.ToString(), nameof(StartApplication));

        // Age invariant is enforced by KidDetails.Create — if we reach here, it passed
        ArgumentException.ThrowIfNullOrWhiteSpace(academicYear, nameof(academicYear));

        Emit(new AdmissionApplicationStarted(
            KidDetails: kidDetails,
            AcademicYear: academicYear.Trim(),
            StartedAt: DateTimeOffset.UtcNow));
    }

    /// <summary>
    /// Adds a guardian contact to the application.
    /// Invariant: application must exist (be started) and must not be finalized.
    /// Multiple guardians are allowed; at least one primary guardian is required before submission.
    /// </summary>
    public void AddGuardian(GuardianContact guardian)
    {
        EnsureApplicationIsStarted();
        EnsureNotFinalized();

        // Once submitted or beyond, guardians cannot be modified
        if (_status > ApplicationStatus.Draft)
            throw new InvalidStateTransitionException(
                Id.Value, _status.ToString(), nameof(AddGuardian));

        Emit(new GuardianDetailsAdded(
            Guardian: guardian,
            AddedAt: DateTimeOffset.UtcNow));
    }

    /// <summary>
    /// Formally submits the application for school review.
    /// Invariant: must currently be in <see cref="ApplicationStatus.Draft"/> status.
    /// Invariant: at least one primary guardian must be attached.
    /// </summary>
    public void SubmitApplication()
    {
        EnsureApplicationIsStarted();
        EnsureNotFinalized();

        if (_status != ApplicationStatus.Draft)
            throw new InvalidStateTransitionException(
                Id.Value, _status.ToString(), nameof(SubmitApplication));

        // Invariant ②: primary guardian presence check
        bool hasPrimaryGuardian = _guardians.Any(g => g.IsPrimary);
        if (!hasPrimaryGuardian)
            throw new MissingPrimaryGuardianException();

        Emit(new AdmissionApplicationSubmitted(SubmittedAt: DateTimeOffset.UtcNow));
    }

    /// <summary>
    /// Moves the application into active review by an admissions officer.
    /// Invariant: must currently be in <see cref="ApplicationStatus.Submitted"/> status.
    /// </summary>
    public void StartReview(string officerId)
    {
        EnsureApplicationIsStarted();
        EnsureNotFinalized();
        ArgumentException.ThrowIfNullOrWhiteSpace(officerId, nameof(officerId));

        if (_status != ApplicationStatus.Submitted)
            throw new InvalidStateTransitionException(
                Id.Value, _status.ToString(), nameof(StartReview));

        Emit(new AdmissionApplicationUnderReview(
            ReviewedByOfficerId: officerId,
            ReviewStartedAt: DateTimeOffset.UtcNow));
    }

    /// <summary>
    /// Approves the application — a terminal action.
    /// Invariant: must currently be in <see cref="ApplicationStatus.UnderReview"/> status.
    /// </summary>
    public void ApproveApplication(string officerId, string? remarks = null)
    {
        EnsureApplicationIsStarted();
        EnsureNotFinalized();
        ArgumentException.ThrowIfNullOrWhiteSpace(officerId, nameof(officerId));

        if (_status != ApplicationStatus.UnderReview)
            throw new InvalidStateTransitionException(
                Id.Value, _status.ToString(), nameof(ApproveApplication));

        Emit(new AdmissionApplicationApproved(
            ApprovedByOfficerId: officerId,
            Remarks: remarks,
            ApprovedAt: DateTimeOffset.UtcNow));
    }

    /// <summary>
    /// Rejects the application — a terminal action.
    /// Invariant: must currently be in <see cref="ApplicationStatus.UnderReview"/> status.
    /// </summary>
    public void RejectApplication(string officerId, string rejectionReason)
    {
        EnsureApplicationIsStarted();
        EnsureNotFinalized();
        ArgumentException.ThrowIfNullOrWhiteSpace(officerId, nameof(officerId));
        ArgumentException.ThrowIfNullOrWhiteSpace(rejectionReason, nameof(rejectionReason));

        if (_status != ApplicationStatus.UnderReview)
            throw new InvalidStateTransitionException(
                Id.Value, _status.ToString(), nameof(RejectApplication));

        Emit(new AdmissionApplicationRejected(
            RejectedByOfficerId: officerId,
            RejectionReason: rejectionReason,
            RejectedAt: DateTimeOffset.UtcNow));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Apply methods — pure state mutations driven by replayed events.
    // NO invariant checks here; these execute during event replay too.
    // ─────────────────────────────────────────────────────────────────────────

    public void Apply(AdmissionApplicationStarted e)
    {
        _isStarted = true;
        _kidDetails = e.KidDetails;
        _academicYear = e.AcademicYear;
        _status = ApplicationStatus.Draft;
    }

    public void Apply(GuardianDetailsAdded e)
    {
        _guardians.Add(e.Guardian);
    }

    public void Apply(AdmissionApplicationSubmitted _)
    {
        _status = ApplicationStatus.Submitted;
    }

    public void Apply(AdmissionApplicationUnderReview _)
    {
        _status = ApplicationStatus.UnderReview;
    }

    public void Apply(AdmissionApplicationApproved _)
    {
        _status = ApplicationStatus.Approved;
    }

    public void Apply(AdmissionApplicationRejected _)
    {
        _status = ApplicationStatus.Rejected;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Private guard helpers — consolidate invariant check logic
    // ─────────────────────────────────────────────────────────────────────────

    private void EnsureApplicationIsStarted()
    {
        if (!_isStarted)
            throw new InvalidOperationException(
                $"Application '{Id.Value}' has not been started yet.");
    }

    private void EnsureNotFinalized()
    {
        if (_status is ApplicationStatus.Approved or ApplicationStatus.Rejected)
            throw new ApplicationFinalizedException(Id.Value, _status.ToString());
    }
}
