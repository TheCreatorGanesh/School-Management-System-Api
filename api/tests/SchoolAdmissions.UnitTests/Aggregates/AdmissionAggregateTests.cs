using FluentAssertions;
using SchoolAdmissions.Core.Aggregates;
using SchoolAdmissions.Core.Exceptions;
using SchoolAdmissions.Core.Identities;
using SchoolAdmissions.Core.ValueObjects;
using Xunit;

namespace SchoolAdmissions.UnitTests.Aggregates;

public sealed class AdmissionAggregateTests
{
    // ── Helpers ───────────────────────────────────────────────────────────────

    private static AdmissionAggregate NewAggregate() =>
        new(AdmissionId.New);

    private static KidDetails ValidKid(int ageYears = 8) =>
        KidDetails.Create(
            "Emma Johnson",
            DateTime.UtcNow.AddYears(-ageYears),
            "Grade 3");

    private static GuardianContact PrimaryGuardian() =>
        GuardianContact.Create("Sarah Johnson", "Mother", "+1-555-0100", "sarah@ex.com", isPrimary: true);

    private static GuardianContact NonPrimaryGuardian() =>
        GuardianContact.Create("Tom Johnson", "Father", "+1-555-0200", "tom@ex.com", isPrimary: false);

    private static GuardianContact SecondaryGuardian() =>
        GuardianContact.Create("Tom Johnson", "Father", "+1-555-0200", "tom@ex.com", isPrimary: false);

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

    // ── Tests ─────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(2)]
    [InlineData(0)]
    public void AdmissionAggregate_StartApplication_WithTooYoungKid_ThrowsInvalidAgeException(int age)
    {
        var agg = NewAggregate();
        var youngKid = () => KidDetails.Create("Baby", DateTime.UtcNow.AddYears(-age), "PreK");

        youngKid.Should().Throw<InvalidAgeException>();
    }

    [Theory]
    [InlineData(19)]
    [InlineData(25)]
    public void AdmissionAggregate_StartApplication_WithTooOldKid_ThrowsInvalidAgeException(int age)
    {
        var oldKid = () => KidDetails.Create("Senior", DateTime.UtcNow.AddYears(-age), "Grade 12");

        oldKid.Should().Throw<InvalidAgeException>();
    }

    [Theory]
    [InlineData(3)]
    [InlineData(10)]
    [InlineData(18)]
    public void AdmissionAggregate_StartApplication_WithAgeAtBoundary_Succeeds(int age)
    {
        var agg = NewAggregate();
        var kid = ValidKid(age);

        var act = () => agg.StartApplication(kid, "2025-2026");

        act.Should().NotThrow();
    }

    [Fact]
    public void AdmissionAggregate_SubmitApplication_WithNoPrimaryGuardian_ThrowsMissingPrimaryGuardianException()
    {
        var agg = NewAggregate();
        agg.StartApplication(ValidKid(), "2025-2026");
        agg.AddGuardian(NonPrimaryGuardian());

        var act = () => agg.SubmitApplication();

        act.Should().Throw<MissingPrimaryGuardianException>()
            .WithMessage("*primary guardian*");
    }

    [Fact]
    public void AdmissionAggregate_SubmitApplication_WithNoGuardianAtAll_ThrowsMissingPrimaryGuardianException()
    {
        var agg = NewAggregate();
        agg.StartApplication(ValidKid(), "2025-2026");

        var act = () => agg.SubmitApplication();

        act.Should().Throw<MissingPrimaryGuardianException>();
    }

    [Fact]
    public void AdmissionAggregate_SubmitApplication_WithPrimaryGuardian_Succeeds()
    {
        var agg = NewAggregate();
        agg.StartApplication(ValidKid(), "2025-2026");
        agg.AddGuardian(PrimaryGuardian());

        var act = () => agg.SubmitApplication();

        act.Should().NotThrow();
    }

    [Fact]
    public void AdmissionAggregate_SubmitApplication_WhileAlreadySubmitted_ThrowsInvalidStateTransitionException()
    {
        var agg = NewAggregate();
        agg.StartApplication(ValidKid(), "2025-2026");
        agg.AddGuardian(PrimaryGuardian());
        agg.SubmitApplication();

        var act = () => agg.SubmitApplication();

        act.Should().Throw<InvalidStateTransitionException>();
    }

    [Fact]
    public void AdmissionAggregate_StartReview_WhileInDraft_ThrowsInvalidStateTransitionException()
    {
        var agg = NewAggregate();
        agg.StartApplication(ValidKid(), "2025-2026");

        var act = () => agg.StartReview("officer-001");

        act.Should().Throw<InvalidStateTransitionException>();
    }

    [Fact]
    public void AdmissionAggregate_ApproveApplication_WhileInSubmittedStatus_ThrowsInvalidStateTransitionException()
    {
        var agg = NewAggregate();
        agg.StartApplication(ValidKid(), "2025-2026");
        agg.AddGuardian(PrimaryGuardian());
        agg.SubmitApplication();

        var act = () => agg.ApproveApplication("officer-001");

        act.Should().Throw<InvalidStateTransitionException>();
    }

    [Fact]
    public void AdmissionAggregate_RejectApplication_WhileInDraft_ThrowsInvalidStateTransitionException()
    {
        var agg = NewAggregate();
        agg.StartApplication(ValidKid(), "2025-2026");

        var act = () => agg.RejectApplication("officer-001", "Skipped required steps");

        act.Should().Throw<InvalidStateTransitionException>();
    }

    [Fact]
    public void AdmissionAggregate_AddGuardian_OnApprovedApplication_ThrowsApplicationFinalizedException()
    {
        var agg = BuildApprovedAggregate();

        var act = () => agg.AddGuardian(PrimaryGuardian());

        act.Should().Throw<ApplicationFinalizedException>()
            .WithMessage("*Approved*");
    }

    [Fact]
    public void AdmissionAggregate_SubmitApplication_OnApprovedApplication_ThrowsApplicationFinalizedException()
    {
        var agg = BuildApprovedAggregate();

        var act = () => agg.SubmitApplication();

        act.Should().Throw<ApplicationFinalizedException>();
    }

    [Fact]
    public void AdmissionAggregate_ApproveApplication_OnRejectedApplication_ThrowsApplicationFinalizedException()
    {
        var agg = BuildRejectedAggregate();

        var act = () => agg.ApproveApplication("officer-001", "Changed mind");

        act.Should().Throw<ApplicationFinalizedException>()
            .WithMessage("*Rejected*");
    }

    [Fact]
    public void AdmissionAggregate_StartReview_OnApprovedApplication_ThrowsApplicationFinalizedException()
    {
        var agg = BuildApprovedAggregate();

        var act = () => agg.StartReview("new-officer");

        act.Should().Throw<ApplicationFinalizedException>();
    }

    [Fact]
    public void AdmissionAggregate_StartApplication_CalledTwice_ThrowsInvalidStateTransitionException()
    {
        var agg = NewAggregate();
        agg.StartApplication(ValidKid(), "2025-2026");

        var act = () => agg.StartApplication(ValidKid(), "2025-2026");

        act.Should().Throw<InvalidStateTransitionException>();
    }

    [Fact]
    public void AdmissionAggregate_AddGuardian_BeforeApplicationStarted_ThrowsInvalidOperationException()
    {
        var agg = NewAggregate();

        var act = () => agg.AddGuardian(PrimaryGuardian());

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void AdmissionAggregate_StartReview_WithBlankOfficerId_ThrowsArgumentException()
    {
        var agg = NewAggregate();
        agg.StartApplication(ValidKid(), "2025-2026");
        agg.AddGuardian(PrimaryGuardian());
        agg.SubmitApplication();

        var act = () => agg.StartReview("  ");

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void AdmissionAggregate_RejectApplication_WithBlankReason_ThrowsArgumentException()
    {
        var agg = BuildUnderReviewAggregate();

        var act = () => agg.RejectApplication("officer-001", "");

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void AdmissionAggregate_FullLifecycle_Approval_CompletesWithoutException()
    {
        var agg = new AdmissionAggregate(AdmissionId.New);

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

    [Fact]
    public void AdmissionAggregate_FullLifecycle_Rejection_CompletesWithoutException()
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

    [Fact]
    public void AdmissionAggregate_AddGuardian_CalledMultipleTimes_AllAreAccepted()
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

    [Fact]
    public void AdmissionAggregate_FullLifecycle_CorrectSequence_AllStepsSucceed()
    {
        var agg = new AdmissionAggregate(AdmissionId.New);

        var step1 = () => agg.StartApplication(ValidKid(), "2025-2026");
        step1.Should().NotThrow("Step 1: StartApplication on a new aggregate");

        var step2 = () => agg.AddGuardian(PrimaryGuardian());
        step2.Should().NotThrow("Step 2: AddGuardian on a Draft aggregate");

        var step3 = () => agg.SubmitApplication();
        step3.Should().NotThrow("Step 3: SubmitApplication with a primary guardian");

        var step4 = () => agg.StartReview("officer-001");
        step4.Should().NotThrow("Step 4: StartReview on a Submitted aggregate");

        var step5 = () => agg.ApproveApplication("officer-001", "Approved");
        step5.Should().NotThrow("Step 5: ApproveApplication on an UnderReview aggregate");
    }

    [Fact]
    public void AdmissionAggregate_Version_IncreasesWithEachEvent()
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

    [Fact]
    public void AdmissionAggregate_Id_RemainsConstantThroughoutLifecycle()
    {
        var id = AdmissionId.New;
        var agg = new AdmissionAggregate(id);

        agg.StartApplication(ValidKid(), "2025-2026");
        agg.AddGuardian(PrimaryGuardian());
        agg.SubmitApplication();

        agg.Id.Should().Be(id);
    }
}
