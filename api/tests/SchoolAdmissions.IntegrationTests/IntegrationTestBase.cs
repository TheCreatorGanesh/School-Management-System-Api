using Bogus;
using Refit;
using SchoolAdmissions.Core.DTOs.Admission;
using SchoolAdmissions.IntegrationTests.Clients;
using SchoolAdmissions.IntegrationTests.Fixtures;

namespace SchoolAdmissions.IntegrationTests;

/// <summary>
/// Base class for integration tests against a running API instance.
/// </summary>
[Collection(RunningApiCollection.Name)]
public abstract class IntegrationTestBase : IDisposable
{
    protected readonly IAdmissionsApiClient Client;
    private static readonly Faker Faker = new();

    protected IntegrationTestBase(RunningApiFixture fixture)
    {
        Client = RestService.For<IAdmissionsApiClient>(fixture.HttpClient, new RefitSettings
        {
            ContentSerializer = new SystemTextJsonContentSerializer()
        });
    }

    // ── Shared request builders ───────────────────────────────────────────────

    protected static StartAdmissionRequest ValidStartRequest(int kidAge = 8) => new() 
        { 
            KidFullName = Faker.Name.FullName(), 
            DateOfBirth = DateTime.UtcNow.AddYears(-kidAge), 
            Grade = $"Grade {Faker.Random.Number(kidAge-5,kidAge-5+20)}", 
            AcademicYear = "2025-2026" 
        };

    protected static AddGuardianRequest PrimaryGuardianRequest() => new(){
        FullName = Faker.Name.FullName(),
        Relationship = "Mother",
        PhoneNumber = Faker.Phone.PhoneNumber(),
        Email = Faker.Internet.Email(),
        IsPrimary = true
    };

    protected static AddGuardianRequest SecondaryGuardianRequest() => new(){
        FullName = Faker.Name.FullName(),
        Relationship = "Father",
        PhoneNumber = Faker.Phone.PhoneNumber(),
        Email = Faker.Internet.Email(),
        IsPrimary = false
    };

    protected static StartReviewRequest ReviewRequest(string officerId = "officer-001") =>
        new() {OfficerId = officerId};

    protected static ApproveAdmissionRequest ApproveRequest(string officerId = "officer-001") =>
        new() {OfficerId = officerId, Remarks = "All requirements verified"};

    protected static RejectAdmissionRequest RejectRequest(string officerId = "officer-001") =>
        new() {OfficerId = officerId, RejectionReason = "Documentation incomplete"};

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
        await WaitForReadModelStatusAsync(id, "Submitted");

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
        await WaitForReadModelStatusAsync(id, "UnderReview");
        return id;
    }

    protected async Task WaitForReadModelStatusAsync(
        string admissionId,
        string expectedStatus,
        TimeSpan? timeout = null)
    {
        timeout ??= TimeSpan.FromSeconds(10);
        var deadline = DateTime.UtcNow + timeout.Value;

        while (DateTime.UtcNow < deadline)
        {
            var response = await Client.GetAdmissionAsync(admissionId);
            if (response.StatusCode == System.Net.HttpStatusCode.OK
                && response.Content?.Status == expectedStatus)
                return;

            await Task.Delay(100);
        }

        var last = await Client.GetAdmissionAsync(admissionId);
        throw new TimeoutException(
            $"Read model for '{admissionId}' did not reach status '{expectedStatus}' within {timeout}. " +
            $"Last status: '{last.Content?.Status ?? "(none)"}'.");
    }

    public void Dispose() { }
}
