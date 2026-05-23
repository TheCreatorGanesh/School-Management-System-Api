using Refit;
using SchoolAdmissions.API.DTOs;
using SchoolAdmissions.Application.ReadModels;
using SchoolAdmissions.IntegrationTests.Clients;
using SchoolAdmissions.IntegrationTests.Fixtures;

namespace SchoolAdmissions.IntegrationTests;

/// <summary>
/// Base class for integration tests.
/// Wires up the <see cref="AdmissionsApiFactory"/> and provides a pre-built
/// <see cref="IAdmissionsApiClient"/> Refit client and common factory methods.
/// </summary>
public abstract class IntegrationTestBase : IClassFixture<AdmissionsApiFactory>, IDisposable
{
    protected readonly IAdmissionsApiClient Client;
    private readonly AdmissionsApiFactory _factory;

    protected IntegrationTestBase(AdmissionsApiFactory factory)
    {
        _factory = factory;

        var httpClient = factory.CreateClient();
        Client = RestService.For<IAdmissionsApiClient>(httpClient, new RefitSettings
        {
            ContentSerializer = new SystemTextJsonContentSerializer()
        });
    }

    // ── Shared request builders ───────────────────────────────────────────────

    protected static StartAdmissionRequest ValidStartRequest(int kidAge = 8) => new(
        KidFullName: "Emma Johnson",
        DateOfBirth: DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-kidAge)),
        Grade: "Grade 3",
        AcademicYear: "2025-2026"
    );

    protected static AddGuardianRequest PrimaryGuardianRequest() => new(
        FullName: "Sarah Johnson",
        Relationship: "Mother",
        PhoneNumber: "+1-555-0100",
        Email: "sarah@example.com",
        IsPrimary: true
    );

    protected static AddGuardianRequest SecondaryGuardianRequest() => new(
        FullName: "Tom Johnson",
        Relationship: "Father",
        PhoneNumber: "+1-555-0200",
        Email: "tom@example.com",
        IsPrimary: false
    );

    protected static StartReviewRequest ReviewRequest(string officerId = "officer-001") =>
        new(OfficerId: officerId);

    protected static ApproveAdmissionRequest ApproveRequest(string officerId = "officer-001") =>
        new(OfficerId: officerId, Remarks: "All requirements verified");

    protected static RejectAdmissionRequest RejectRequest(string officerId = "officer-001") =>
        new(OfficerId: officerId, RejectionReason: "Documentation incomplete");

    /// <summary>
    /// Runs through the full happy-path lifecycle up to and including Submission.
    /// Returns the admission ID to continue the test.
    /// </summary>
    protected async Task<string> CreateSubmittedApplicationAsync()
    {
        var startResp = await Client.StartAdmissionAsync(ValidStartRequest());
        var id = startResp.Content!.AdmissionId;

        await Client.AddGuardianAsync(id, PrimaryGuardianRequest());
        await Client.SubmitAdmissionAsync(id);
        await Task.Delay(50); // allow in-memory read model projection to settle

        return id;
    }

    /// <summary>
    /// Runs through Draft → Submitted → UnderReview.
    /// Returns the admission ID.
    /// </summary>
    protected async Task<string> CreateUnderReviewApplicationAsync()
    {
        var id = await CreateSubmittedApplicationAsync();
        await Client.StartReviewAsync(id, ReviewRequest());
        await Task.Delay(50);
        return id;
    }

    public void Dispose() { /* factory lifecycle managed by IClassFixture */ }
}
