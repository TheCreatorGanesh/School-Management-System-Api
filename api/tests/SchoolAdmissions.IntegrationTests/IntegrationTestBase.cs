using SchoolAdmissions.IntegrationTests.Clients;
using SchoolAdmissions.IntegrationTests.Fixtures;

namespace SchoolAdmissions.IntegrationTests;

/// <summary>
/// Base class for integration tests against a running API instance.
/// </summary>
[Collection(RunningApiCollection.Name)]
public abstract class IntegrationTestBase : IDisposable
{
    protected readonly IAuthApiClient AuthClient;
    protected readonly IAdmissionsApiClient AdmissionsClient;
    protected readonly IFacultyApiClient FacultyClient;
    protected readonly IProfileApiClient ProfileClient;
    protected readonly IProfileApiClient UnauthenticatedProfileClient;
    protected readonly ISearchApiClient SearchClient;
    protected readonly INotificationsApiClient NotificationsClient;
    protected readonly IHealthApiClient HealthClient;
    protected readonly IStudentsApiClient StudentsClient;

    private readonly HttpClient _unauthenticatedHttpClient;

    protected IntegrationTestBase(RunningApiFixture fixture)
    {
        var httpClient = fixture.HttpClient;

        AuthClient = RefitClientFactory.Create<IAuthApiClient>(httpClient);
        AdmissionsClient = RefitClientFactory.Create<IAdmissionsApiClient>(httpClient);
        FacultyClient = RefitClientFactory.Create<IFacultyApiClient>(httpClient);
        ProfileClient = RefitClientFactory.Create<IProfileApiClient>(httpClient);
        SearchClient = RefitClientFactory.Create<ISearchApiClient>(httpClient);
        NotificationsClient = RefitClientFactory.Create<INotificationsApiClient>(httpClient);
        HealthClient = RefitClientFactory.Create<IHealthApiClient>(httpClient);
        StudentsClient = RefitClientFactory.Create<IStudentsApiClient>(httpClient);

        _unauthenticatedHttpClient = RefitClientFactory.CreateUnauthenticatedHttpClient(
            httpClient.BaseAddress!,
            httpClient.Timeout);
        UnauthenticatedProfileClient = RefitClientFactory.Create<IProfileApiClient>(_unauthenticatedHttpClient);
    }

    public void Dispose() => _unauthenticatedHttpClient.Dispose();
}
