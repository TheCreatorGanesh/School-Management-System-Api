using System.Net;
using FluentAssertions;
using SchoolAdmissions.Core.DTOs;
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
    private string AuthHeader { get; set; } = string.Empty;

    protected IntegrationTestBase(RunningApiFixture fixture)
    {
        Client = RestService.For<IAdmissionsApiClient>(fixture.HttpClient, new RefitSettings
        {
            ContentSerializer = new SystemTextJsonContentSerializer()
        });
    }

    protected async Task<string> GetAuthHeaderAsync()
    {
        if (AuthHeader == string.Empty)
        {
            var loginResponse = await Client.LoginAsync(new LoginRequest
            {
                StaffId = "erodriguez_staff",
                Password = "securePassword123"
            });
            loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            AuthHeader = $"Bearer {loginResponse.Content!.Token}";
        }
        return AuthHeader;
    }

    public void Dispose() { }
}
