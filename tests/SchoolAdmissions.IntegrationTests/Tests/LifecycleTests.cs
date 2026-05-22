using FluentAssertions;
using SchoolAdmissions.IntegrationTests.Fixtures;

namespace SchoolAdmissions.IntegrationTests.Tests;

/// <summary>
/// Integration tests for the full state machine lifecycle including:
///   - POST /api/admissions/{id}/submit
///   - POST /api/admissions/{id}/review
///   - POST /api/admissions/{id}/approve
///   - POST /api/admissions/{id}/reject
/// </summary>
public sealed class LifecycleTests(AdmissionsApiFactory factory)
    : IntegrationTestBase(factory)
{
    // ── Submit ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Submit_WithPrimaryGuardian_Returns200AndSubmittedStatus()
    {
        var id = (await Client.StartAdmissionAsync(ValidStartRequest())).Content!.AdmissionId;
        await Client.AddGuardianAsync(id, PrimaryGuardianRequest());

        var response = await Client.SubmitAdmissionAsync(id);

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        response.Content!.Status.Should().Be("Submitted");
    }

    [Fact]
    public async Task Submit_WithNoPrimaryGuardian_Returns400()
    {
        var id = (await Client.StartAdmissionAsync(ValidStartRequest())).Content!.AdmissionId;
        // Add only a non-primary guardian
        await Client.AddGuardianAsync(id, SecondaryGuardianRequest());

        var response = await Client.SubmitAdmissionAsync(id);

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Submit_WithNoGuardianAtAll_Returns400()
    {
        var id = (await Client.StartAdmissionAsync(ValidStartRequest())).Content!.AdmissionId;

        var response = await Client.SubmitAdmissionAsync(id);

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Submit_CalledTwice_Returns400OnSecondCall()
    {
        var id = await CreateSubmittedApplicationAsync();

        // Second submit
        var response = await Client.SubmitAdmissionAsync(id);

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
    }

    // ── Start Review ──────────────────────────────────────────────────────────

    [Fact]
    public async Task StartReview_OnSubmittedApplication_Returns200AndUnderReviewStatus()
    {
        var id = await CreateSubmittedApplicationAsync();

        var response = await Client.StartReviewAsync(id, ReviewRequest("officer-99"));

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        response.Content!.Status.Should().Be("UnderReview");
        response.Content.OfficerId.Should().Be("officer-99");
    }

    [Fact]
    public async Task StartReview_OnDraftApplication_Returns400()
    {
        var id = (await Client.StartAdmissionAsync(ValidStartRequest())).Content!.AdmissionId;

        var response = await Client.StartReviewAsync(id, ReviewRequest());

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
    }

    // ── Approve ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task Approve_OnUnderReviewApplication_Returns200AndApprovedStatus()
    {
        var id = await CreateUnderReviewApplicationAsync();

        var response = await Client.ApproveAdmissionAsync(id, ApproveRequest("officer-A"));

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        response.Content!.Status.Should().Be("Approved");
        response.Content.OfficerId.Should().Be("officer-A");
        response.Content.Remarks.Should().Be("All requirements verified");
    }

    [Fact]
    public async Task Approve_OnSubmittedApplication_Returns400()
    {
        // Not under review yet — trying to skip the review step
        var id = await CreateSubmittedApplicationAsync();

        var response = await Client.ApproveAdmissionAsync(id, ApproveRequest());

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
    }

    // ── Reject ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Reject_OnUnderReviewApplication_Returns200AndRejectedStatus()
    {
        var id = await CreateUnderReviewApplicationAsync();

        var response = await Client.RejectAdmissionAsync(id, RejectRequest("officer-B"));

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        response.Content!.Status.Should().Be("Rejected");
        response.Content.OfficerId.Should().Be("officer-B");
    }

    [Fact]
    public async Task Reject_OnDraftApplication_Returns400()
    {
        var id = (await Client.StartAdmissionAsync(ValidStartRequest())).Content!.AdmissionId;

        var response = await Client.RejectAdmissionAsync(id, RejectRequest());

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
    }

    // ── Terminal lock invariant ───────────────────────────────────────────────

    [Fact]
    public async Task ApproveAgain_OnAlreadyApprovedApplication_Returns400()
    {
        var id = await CreateUnderReviewApplicationAsync();
        await Client.ApproveAdmissionAsync(id, ApproveRequest());

        // Second approval attempt
        var response = await Client.ApproveAdmissionAsync(id, ApproveRequest("officer-2"));

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Reject_OnAlreadyRejectedApplication_Returns400()
    {
        var id = await CreateUnderReviewApplicationAsync();
        await Client.RejectAdmissionAsync(id, RejectRequest());

        var response = await Client.RejectAdmissionAsync(id, RejectRequest("officer-2"));

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Approve_OnRejectedApplication_Returns400()
    {
        var id = await CreateUnderReviewApplicationAsync();
        await Client.RejectAdmissionAsync(id, RejectRequest());

        var response = await Client.ApproveAdmissionAsync(id, ApproveRequest());

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
    }

    // ── Full lifecycle end-to-end ─────────────────────────────────────────────

    [Fact]
    public async Task FullLifecycleThroughApproval_AllStepsSucceed()
    {
        // 1. Start
        var startResp = await Client.StartAdmissionAsync(ValidStartRequest());
        startResp.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);
        var id = startResp.Content!.AdmissionId;

        // 2. Add two guardians
        (await Client.AddGuardianAsync(id, PrimaryGuardianRequest()))
            .StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        (await Client.AddGuardianAsync(id, SecondaryGuardianRequest()))
            .StatusCode.Should().Be(System.Net.HttpStatusCode.OK);

        // 3. Submit
        (await Client.SubmitAdmissionAsync(id))
            .StatusCode.Should().Be(System.Net.HttpStatusCode.OK);

        // 4. Review
        (await Client.StartReviewAsync(id, ReviewRequest("officer-001")))
            .StatusCode.Should().Be(System.Net.HttpStatusCode.OK);

        // 5. Approve
        var approveResp = await Client.ApproveAdmissionAsync(id, ApproveRequest("officer-001"));
        approveResp.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        approveResp.Content!.Status.Should().Be("Approved");
    }
}
