using SchoolAdmissions.IntegrationTests.Clients;
using SchoolAdmissions.IntegrationTests.Fixtures;
using Refit;

namespace SchoolAdmissions.IntegrationTests;

/// <summary>
/// Base class for integration tests against a running API instance.
/// </summary>
[Collection(RunningApiCollection.Name)]
public abstract class IntegrationTestBase : IDisposable
{
    protected readonly IAdmissionsApiClient Client;

    protected IntegrationTestBase(RunningApiFixture fixture)
    {
        Client = RestService.For<IAdmissionsApiClient>(fixture.HttpClient, new RefitSettings
        {
            ContentSerializer = new SystemTextJsonContentSerializer()
        });
    }

    public void Dispose() { }
}
