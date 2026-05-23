using FluentAssertions;
using SchoolAdmissions.IntegrationTests.Fixtures;

namespace SchoolAdmissions.IntegrationTests.Tests;

/// <summary>
/// Integration tests for <c>GET /api/admissions/{id}</c>.
/// Verifies that the read model is correctly populated and reflects
/// the state of the aggregate after each command.
/// </summary>
public sealed class ReadModelTests(AdmissionsApiFactory factory)
    : IntegrationTestBase(factory)
{
    // ── Basic read ────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAdmission_AfterStart_ReturnsCorrectReadModel()
    {
        var startResp = await Client.StartAdmissionAsync(ValidStartRequest());
        var id = startResp.Content!.AdmissionId;

        var readResp = await Client.GetAdmissionAsync(id);

        readResp.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        var rm = readResp.Content!;
        rm.AdmissionId.Should().Be(id);
        rm.KidFullName.Should().Be("Emma Johnson");
        rm.AcademicYear.Should().Be("2025-2026");
        rm.Status.Should().Be("Draft");
        rm.Grade.Should().Be("Grade 3");
    }

    [Fact]
    public async Task GetAdmission_AfterGuardianAdded_ReturnsGuardianInReadModel()
    {
        var id = (await Client.StartAdmissionAsync(ValidStartRequest())).Content!.AdmissionId;
        await Client.AddGuardianAsync(id, PrimaryGuardianRequest());

        var rm = (await Client.GetAdmissionAsync(id)).Content!;

        rm.Guardians.Should().HaveCount(1);
        rm.Guardians[0].FullName.Should().Be("Sarah Johnson");
        rm.Guardians[0].IsPrimary.Should().BeTrue();
        rm.Guardians[0].Email.Should().Be("sarah@example.com");
    }

    [Fact]
    public async Task GetAdmission_AfterMultipleGuardians_ReturnsAllGuardians()
    {
        var id = (await Client.StartAdmissionAsync(ValidStartRequest())).Content!.AdmissionId;
        await Client.AddGuardianAsync(id, PrimaryGuardianRequest());
        await Client.AddGuardianAsync(id, SecondaryGuardianRequest());

        var rm = (await Client.GetAdmissionAsync(id)).Content!;

        rm.Guardians.Should().HaveCount(2);
        rm.Guardians.Should().ContainSingle(g => g.IsPrimary);
        rm.Guardians.Should().ContainSingle(g => !g.IsPrimary);
    }

    [Fact]
    public async Task GetAdmission_AfterSubmit_HasSubmittedStatus()
    {
        var id = await CreateSubmittedApplicationAsync();

        var rm = (await Client.GetAdmissionAsync(id)).Content!;

        rm.Status.Should().Be("Submitted");
        rm.SubmittedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task GetAdmission_AfterReview_HasUnderReviewStatusAndOfficerId()
    {
        var id = await CreateUnderReviewApplicationAsync();

        var rm = (await Client.GetAdmissionAsync(id)).Content!;

        rm.Status.Should().Be("UnderReview");
        rm.ReviewingOfficerId.Should().Be("officer-001");
        rm.ReviewStartedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task GetAdmission_AfterApproval_HasApprovedStatusAndRemarks()
    {
        var id = await CreateUnderReviewApplicationAsync();
        await Client.ApproveAdmissionAsync(id, ApproveRequest("officer-001"));

        var rm = (await Client.GetAdmissionAsync(id)).Content!;

        rm.Status.Should().Be("Approved");
        rm.DecidingOfficerId.Should().Be("officer-001");
        rm.DecisionRemarks.Should().Be("All requirements verified");
        rm.DecidedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task GetAdmission_AfterRejection_HasRejectedStatusAndReason()
    {
        var id = await CreateUnderReviewApplicationAsync();
        await Client.RejectAdmissionAsync(id, RejectRequest("officer-002"));

        var rm = (await Client.GetAdmissionAsync(id)).Content!;

        rm.Status.Should().Be("Rejected");
        rm.DecidingOfficerId.Should().Be("officer-002");
        rm.DecisionRemarks.Should().Be("Documentation incomplete");
        rm.DecidedAt.Should().NotBeNull();
    }

    // ── Not found ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetAdmission_WithNonExistentId_Returns404()
    {
        var response = await Client.GetAdmissionAsync("admissionid-00000000-0000-0000-0000-000000000000");

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetAdmission_WithMalformedId_Returns404()
    {
        var response = await Client.GetAdmissionAsync("totally-invalid-id");

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.NotFound);
    }
}
