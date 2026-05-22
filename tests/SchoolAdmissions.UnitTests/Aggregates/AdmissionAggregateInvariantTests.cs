using FluentAssertions;
using SchoolAdmissions.Domain.Aggregates;
using SchoolAdmissions.Domain.Exceptions;
using SchoolAdmissions.Domain.Identities;
using SchoolAdmissions.Domain.ValueObjects;

namespace SchoolAdmissions.UnitTests.Aggregates;

/// <summary>
/// Tests every business invariant enforced by <see cref="AdmissionAggregate"/>.
///
/// Strategy:
///   - Instantiate the aggregate directly (no EventFlow infrastructure needed).
///   - Call command methods and assert on exceptions or successful execution.
///   - Apply methods are implicitly tested as they drive state changes that
///     subsequent commands validate against.
/// </summary>
public sealed class AdmissionAggregateInvariantTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    private static AdmissionAggregate NewAggregate() =>
        new(AdmissionId.New);

    private static KidDetails ValidKid(int ageYears = 8) =>
        KidDetails.Create(
            "Emma Johnson",
            DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-ageYears)),
            "Grade 3");

    private static GuardianContact PrimaryGuardian() =>
        GuardianContact.Create("Sarah Johnson", "Mother", "+1-555-0100", "sarah@ex.com", isPrimary: true);

    private static GuardianContact NonPrimaryGuardian() =>
        GuardianContact.Create("Tom Johnson", "Father", "+1-555-0200", "tom@ex.com", isPrimary: false);

    // ═════════════════════════════════════════════════════════════════════════
    // Invariant ①: Age must be between 3 and 18
    // ═════════════════════════════════════════════════════════════════════════

    [Theory]
    [InlineData(2)]
    [InlineData(0)]
    public void StartApplication_WithTooYoungKid_ThrowsInvalidAgeException(int age)
    {
        var agg = NewAggregate();
        var youngKid = () => KidDetails.Create("Baby", DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-age)), "PreK");

        youngKid.Should().Throw<InvalidAgeException>();
    }

    [Theory]
    [InlineData(19)]
    [InlineData(25)]
    public void StartApplication_WithTooOldKid_ThrowsInvalidAgeException(int age)
    {
        var oldKid = () => KidDetails.Create("Senior", DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-age)), "Grade 12");

        oldKid.Should().Throw<InvalidAgeException>();
    }

    [Theory]
    [InlineData(3)]
    [InlineData(10)]
    [InlineData(18)]
    public void StartApplication_WithAgeAtBoundary_Succeeds(int age)
    {
        var agg = NewAggregate();
        var kid = ValidKid(age);

        var act = () => agg.StartApplication(kid, "2025-2026");

        act.Should().NotThrow();
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Invariant ②: At least one primary guardian before submission
    // ═════════════════════════════════════════════════════════════════════════

    [Fact]
    public void SubmitApplication_WithNoPrimaryGuardian_ThrowsMissingPrimaryGuardianException()
    {
        var agg = NewAggregate();
        agg.StartApplication(ValidKid(), "2025-2026");
        // Add only a non-primary guardian
        agg.AddGuardian(NonPrimaryGuardian());

        var act = () => agg.SubmitApplication();

        act.Should().Throw<MissingPrimaryGuardianException>()
            .WithMessage("*primary guardian*");
    }

    [Fact]
    public void SubmitApplication_WithNoGuardianAtAll_ThrowsMissingPrimaryGuardianException()
    {
        var agg = NewAggregate();
        agg.StartApplication(ValidKid(), "2025-2026");

        var act = () => agg.SubmitApplication();

        act.Should().Throw<MissingPrimaryGuardianException>();
    }

    [Fact]
    public void SubmitApplication_WithPrimaryGuardian_Succeeds()
    {
        var agg = NewAggregate();
        agg.StartApplication(ValidKid(), "2025-2026");
        agg.AddGuardian(PrimaryGuardian());

        var act = () => agg.SubmitApplication();

        act.Should().NotThrow();
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Invariant ③: Sequential state transitions only
    // ═════════════════════════════════════════════════════════════════════════

    [Fact]
    public void SubmitApplication_WhileAlreadySubmitted_ThrowsInvalidStateTransition()
    {
        var agg = NewAggregate();
        agg.StartApplication(ValidKid(), "2025-2026");
        agg.AddGuardian(PrimaryGuardian());
        agg.SubmitApplication();

        var act = () => agg.SubmitApplication();  // second submit

        act.Should().Throw<InvalidStateTransitionException>();
    }

    [Fact]
    public void StartReview_WhileInDraft_ThrowsInvalidStateTransition()
    {
        var agg = NewAggregate();
        agg.StartApplication(ValidKid(), "2025-2026");

        var act = () => agg.StartReview("officer-001");

        act.Should().Throw<InvalidStateTransitionException>();
    }

    [Fact]
    public void ApproveApplication_WhileInSubmittedStatus_ThrowsInvalidStateTransition()
    {
        var agg = NewAggregate();
        agg.StartApplication(ValidKid(), "2025-2026");
        agg.AddGuardian(PrimaryGuardian());
        agg.SubmitApplication();

        // Skip review — try to approve directly from Submitted
        var act = () => agg.ApproveApplication("officer-001");

        act.Should().Throw<InvalidStateTransitionException>();
    }

    [Fact]
    public void RejectApplication_WhileInDraft_ThrowsInvalidStateTransition()
    {
        var agg = NewAggregate();
        agg.StartApplication(ValidKid(), "2025-2026");

        var act = () => agg.RejectApplication("officer-001", "Skipped required steps");

        act.Should().Throw<InvalidStateTransitionException>();
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Invariant ④: No modifications once Approved or Rejected (terminal lock)
    // ═════════════════════════════════════════════════════════════════════════

    [Fact]
    public void AddGuardian_OnApprovedApplication_ThrowsApplicationFinalizedException()
    {
        var agg = BuildApprovedAggregate();

        var act = () => agg.AddGuardian(PrimaryGuardian());

        act.Should().Throw<ApplicationFinalizedException>()
            .WithMessage("*Approved*");
    }

    [Fact]
    public void SubmitApplication_OnApprovedApplication_ThrowsApplicationFinalizedException()
    {
        var agg = BuildApprovedAggregate();

        var act = () => agg.SubmitApplication();

        act.Should().Throw<ApplicationFinalizedException>();
    }

    [Fact]
    public void ApproveApplication_OnRejectedApplication_ThrowsApplicationFinalizedException()
    {
        var agg = BuildRejectedAggregate();

        var act = () => agg.ApproveApplication("officer-001", "Changed mind");

        act.Should().Throw<ApplicationFinalizedException>()
            .WithMessage("*Rejected*");
    }

    [Fact]
    public void StartReview_OnApprovedApplication_ThrowsApplicationFinalizedException()
    {
        var agg = BuildApprovedAggregate();

        var act = () => agg.StartReview("new-officer");

        act.Should().Throw<ApplicationFinalizedException>();
    }

    // ── Double-start guard ────────────────────────────────────────────────────

    [Fact]
    public void StartApplication_CalledTwice_ThrowsInvalidStateTransition()
    {
        var agg = NewAggregate();
        agg.StartApplication(ValidKid(), "2025-2026");

        var act = () => agg.StartApplication(ValidKid(), "2025-2026");

        act.Should().Throw<InvalidStateTransitionException>();
    }

    [Fact]
    public void AddGuardian_BeforeApplicationStarted_ThrowsInvalidOperationException()
    {
        var agg = NewAggregate();

        var act = () => agg.AddGuardian(PrimaryGuardian());

        act.Should().Throw<InvalidOperationException>();
    }

    // ── Blank officer ID guard ────────────────────────────────────────────────

    [Fact]
    public void StartReview_WithBlankOfficerId_ThrowsArgumentException()
    {
        var agg = NewAggregate();
        agg.StartApplication(ValidKid(), "2025-2026");
        agg.AddGuardian(PrimaryGuardian());
        agg.SubmitApplication();

        var act = () => agg.StartReview("  ");

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void RejectApplication_WithBlankReason_ThrowsArgumentException()
    {
        var agg = BuildUnderReviewAggregate();

        var act = () => agg.RejectApplication("officer-001", "");

        act.Should().Throw<ArgumentException>();
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Private aggregate builders for terminal-state tests
    // ═════════════════════════════════════════════════════════════════════════

    private static AdmissionAggregate BuildUnderReviewAggregate()
    {
        var agg = NewAggregate();
        agg.StartApplication(ValidKid(), "2025-2026");
        agg.AddGuardian(PrimaryGuardian());
        agg.SubmitApplication();
        agg.StartReview("officer-001");
        return agg;
    }

    private static AdmissionAggregate BuildApprovedAggregate()
    {
        var agg = BuildUnderReviewAggregate();
        agg.ApproveApplication("officer-001", "All clear");
        return agg;
    }

    private static AdmissionAggregate BuildRejectedAggregate()
    {
        var agg = BuildUnderReviewAggregate();
        agg.RejectApplication("officer-001", "Incomplete documents");
        return agg;
    }
}
