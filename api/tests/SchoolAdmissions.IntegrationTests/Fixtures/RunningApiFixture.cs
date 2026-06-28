using System.Net.Http.Headers;
using System.Net.Http.Json;
using SchoolAdmissions.Core.DTOs;

namespace SchoolAdmissions.IntegrationTests.Fixtures;

/// <summary>
/// Connects to a <b>running</b> School Admissions API instance (local, Docker, etc.).
/// Integration tests fail at fixture initialization if the API is not reachable and healthy.
/// </summary>
public sealed class RunningApiFixture : IAsyncLifetime, IDisposable
{
    public HttpClient HttpClient { get; private set; } = null!;
    public string AuthHeader { get; private set; } = string.Empty;

    /// <summary>
    /// Resolved when the fixture is created (not from the API container's environment).
    /// </summary>
    public string BaseAddress { get; } = IntegrationTestConfiguration.ResolveBaseUrl();

    public async Task InitializeAsync()
    {
        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (message, cert, chain, errors) =>
            {
                if (message.RequestUri?.Host == "localhost" || message.RequestUri?.Host == "127.0.0.1")
                    return true;
                return errors == System.Net.Security.SslPolicyErrors.None;
            }
        };

        HttpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri(BaseAddress + "/"),
            Timeout = TimeSpan.FromSeconds(30)
        };

        Exception? lastError = null;
        var isHealthy = false;

        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                using var response = await HttpClient.GetAsync("/health");
                if (!response.IsSuccessStatusCode)
                {
                    lastError = new HttpRequestException(
                        $"GET /health returned {(int)response.StatusCode} {response.StatusCode}.");
                    continue;
                }

                var health = await response.Content.ReadFromJsonAsync<HealthCheckResponse>();
                if (health?.Status == "Healthy")
                {
                    isHealthy = true;
                    break;
                }

                lastError = new InvalidOperationException(
                    health is null
                        ? "Health endpoint returned an empty body."
                        : $"API reported status '{health.Status}'{(health.Reason is null ? "" : $": {health.Reason}")}.");
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                lastError = ex;
            }

            if (attempt < 2)
                await Task.Delay(TimeSpan.FromSeconds(1));
        }

        if (!isHealthy)
        {
            throw new InvalidOperationException(
                $"Integration tests require a running School Admissions API at {BaseAddress}. " +
                $"Start the API and PostgreSQL, then run tests again. " +
                $"Set {IntegrationTestConfiguration.ApiUrlEnvironmentVariableName} in your shell or IDE, " +
                $"add it to docker/.env (for host runs), or set IntegrationTests:BaseUrl in appsettings.json. " +
                $"Last error: {lastError?.Message}",
                lastError);
        }

        // Perform login once to get the authorization header
        using var loginResponse = await HttpClient.PostAsJsonAsync("api/v1/auth/login", new LoginRequest
        {
            StaffId = "erodriguez_staff",
            Password = "securePassword123"
        });

        if (!loginResponse.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Pre-login failed during test fixture initialization with status code {loginResponse.StatusCode}.");
        }

        var loginContent = await loginResponse.Content.ReadFromJsonAsync<LoginResponse>();
        if (loginContent is null || string.IsNullOrWhiteSpace(loginContent.Token))
        {
            throw new InvalidOperationException("Pre-login returned an empty token.");
        }

        AuthHeader = $"Bearer {loginContent.Token}";
        HttpClient.DefaultRequestHeaders.Authorization = AuthenticationHeaderValue.Parse(AuthHeader);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => HttpClient.Dispose();
}
