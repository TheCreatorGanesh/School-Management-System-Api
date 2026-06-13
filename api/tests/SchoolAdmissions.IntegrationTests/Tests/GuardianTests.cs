using FluentAssertions;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Core.DTOs.Admission;
using SchoolAdmissions.IntegrationTests.Fixtures;

namespace SchoolAdmissions.IntegrationTests.Tests;

/// <summary>
/// Integration tests for <c>POST /api/admissions/{id}/guardian</c>.
/// </summary>
public sealed class GuardianTests(RunningApiFixture fixture)
    : IntegrationTestBase(fixture)
{
    // ── Happy-path ────────────────────────────────────────────────────────────

    [Fact]
    public async Task AddGuardian_WithValidPrimaryGuardian_Returns200()
    {
        var startResp = await Client.StartAdmissionAsync(ValidStartRequest());
        var id = startResp.Content!.AdmissionId;
        
        var primaryGuardianRequest = PrimaryGuardianRequest();
        var response = await Client.AddGuardianAsync(id, primaryGuardianRequest);

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        response.Content!.IsPrimary.Should().BeTrue();
        response.Content.GuardianFullName.Should().Be(primaryGuardianRequest.FullName);
    }

    [Fact]
    public async Task AddGuardian_WithSecondaryGuardian_Returns200WithIsPrimaryFalse()
    {
        var id = (await Client.StartAdmissionAsync(ValidStartRequest())).Content!.AdmissionId;

        var response = await Client.AddGuardianAsync(id, SecondaryGuardianRequest());

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        response.Content!.IsPrimary.Should().BeFalse();
    }

    [Fact]
    public async Task AddGuardian_MultipleTimes_AllReturn200()
    {
        var id = (await Client.StartAdmissionAsync(ValidStartRequest())).Content!.AdmissionId;

        for (var i = 0; i < 3; i++)
        {
            var req = new AddGuardianRequest(){
                FullName = $"Guardian {i}",
                Relationship = "Relative",
                PhoneNumber = $"+1-555-010{i}",
                Email = $"guardian{i}@example.com",
                IsPrimary = i == 0
            };

            var resp = await Client.AddGuardianAsync(id, req);
            resp.StatusCode.Should().Be(System.Net.HttpStatusCode.OK, $"guardian {i} should be accepted");
        }
    }

    // ── Invariant: cannot add guardian after submission ────────────────────────

    [Fact]
    public async Task AddGuardian_AfterApplicationSubmitted_Returns400()
    {
        var id = await CreateSubmittedApplicationAsync();

        // Try to add a guardian to an already-submitted application
        var response = await Client.AddGuardianAsync(id, SecondaryGuardianRequest());

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
    }

    // ── Invariant: invalid admission ID ───────────────────────────────────────

    [Fact]
    public async Task AddGuardian_WithNonExistentId_Returns404()
    {
        var response = await Client.AddGuardianAsync("non-existent-id-xyz", PrimaryGuardianRequest());

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.NotFound);
    }

    // ── Model validation ──────────────────────────────────────────────────────

    [Fact]
    public async Task AddGuardian_WithInvalidEmail_Returns400()
    {
        var id = (await Client.StartAdmissionAsync(ValidStartRequest())).Content!.AdmissionId;

        var badRequest = PrimaryGuardianRequest() with { Email = "not-an-email" };
        var response = await Client.AddGuardianAsync(id, badRequest);

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
    }
}
