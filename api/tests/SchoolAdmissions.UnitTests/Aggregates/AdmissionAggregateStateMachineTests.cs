using FluentAssertions;
using SchoolAdmissions.Domain.Aggregates;
using SchoolAdmissions.Domain.Identities;
using SchoolAdmissions.Domain.ValueObjects;

namespace SchoolAdmissions.UnitTests.Aggregates;

/// <summary>
/// Tests that the full happy-path state machine transitions work correctly.
/// Verifies that each command method succeeds when called in the correct order,
/// and that the full lifecycle Draft → Submitted → UnderReview → Approved/Rejected
/// completes without throwing.
/// </summary>
public sealed class AdmissionAggregateStateMachineTests
{
    private static KidDetails ValidKid() =>
        KidDetails.Create(
            "Emma Johnson",
            DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-8)),
            "Grade 3");

    private static GuardianContact PrimaryGuardian() =>
        GuardianContact.Create("Sarah Johnson", "Mother", "+1-555-0100", "sarah@ex.com", true);

    private static GuardianContact SecondaryGuardian() =>
        GuardianContact.Create("Tom Johnson", "Father", "+1-555-0200", "tom@ex.com", false);

    // ── Full happy-path: Draft → Approved ─────────────────────────────────────

    [Fact]
    public void FullLifecycle_Approval_CompletesWithoutException()
    {
        var agg = new AdmissionAggregate(AdmissionId.New);

        // Act — entire lifecycle in sequence
        var act = () =>
        {
            agg.StartApplication(ValidKid(), "2025-2026");
            agg.AddGuardian(PrimaryGuardian());
            agg.AddGuardian(SecondaryGuardian());
            agg.SubmitApplication();
            agg.StartReview("officer-001");
            agg.ApproveApplication("officer-001", "All requirements met");
        };

        act.Should().NotThrow();
    }

    // ── Full happy-path: Draft → Rejected ─────────────────────────────────────

    [Fact]
    public void FullLifecycle_Rejection_CompletesWithoutException()
    {
        var agg = new AdmissionAggregate(AdmissionId.New);

        var act = () =>
        {
            agg.StartApplication(ValidKid(), "2025-2026");
            agg.AddGuardian(PrimaryGuardian());
            agg.SubmitApplication();
            agg.StartReview("officer-002");
            agg.RejectApplication("officer-002", "Documents expired");
        };

        act.Should().NotThrow();
    }

    // ── Multiple guardians are allowed ────────────────────────────────────────

    [Fact]
    public void AddGuardian_CalledMultipleTimes_AllAreAccepted()
    {
        var agg = new AdmissionAggregate(AdmissionId.New);
        agg.StartApplication(ValidKid(), "2025-2026");

        var act = () =>
        {
            for (var i = 0; i < 5; i++)
            {
                var g = GuardianContact.Create(
                    $"Guardian {i}", "Relative", $"+1-555-010{i}",
                    $"guardian{i}@example.com", i == 0);
                agg.AddGuardian(g);
            }
        };

        act.Should().NotThrow();
    }

    // ── State sequence is strictly enforced ───────────────────────────────────

    [Fact]
    public void CorrectSequence_NoExceptions_AllStepsSucceed()
    {
        // Each step should succeed in isolation when sequenced correctly
        var agg = new AdmissionAggregate(AdmissionId.New);

        // Step 1: Start
        var step1 = () => agg.StartApplication(ValidKid(), "2025-2026");
        step1.Should().NotThrow("Step 1: StartApplication on a new aggregate");

        // Step 2: Add guardian
        var step2 = () => agg.AddGuardian(PrimaryGuardian());
        step2.Should().NotThrow("Step 2: AddGuardian on a Draft aggregate");

        // Step 3: Submit
        var step3 = () => agg.SubmitApplication();
        step3.Should().NotThrow("Step 3: SubmitApplication with a primary guardian");

        // Step 4: Review
        var step4 = () => agg.StartReview("officer-001");
        step4.Should().NotThrow("Step 4: StartReview on a Submitted aggregate");

        // Step 5: Approve
        var step5 = () => agg.ApproveApplication("officer-001", "Approved");
        step5.Should().NotThrow("Step 5: ApproveApplication on an UnderReview aggregate");
    }

    // ── Version increments with each event ───────────────────────────────────

    [Fact]
    public void AggregateVersion_IncreasesWithEachEvent()
    {
        var agg = new AdmissionAggregate(AdmissionId.New);

        agg.Version.Should().Be(0, "fresh aggregate has version 0");

        agg.StartApplication(ValidKid(), "2025-2026");
        agg.Version.Should().Be(1);

        agg.AddGuardian(PrimaryGuardian());
        agg.Version.Should().Be(2);

        agg.SubmitApplication();
        agg.Version.Should().Be(3);

        agg.StartReview("officer-001");
        agg.Version.Should().Be(4);

        agg.ApproveApplication("officer-001", "Approved");
        agg.Version.Should().Be(5);
    }

    // ── Aggregate ID is preserved ─────────────────────────────────────────────

    [Fact]
    public void AggregateId_RemainsConstantThroughoutLifecycle()
    {
        var id = AdmissionId.New;
        var agg = new AdmissionAggregate(id);

        agg.StartApplication(ValidKid(), "2025-2026");
        agg.AddGuardian(PrimaryGuardian());
        agg.SubmitApplication();

        agg.Id.Should().Be(id);
    }
}
