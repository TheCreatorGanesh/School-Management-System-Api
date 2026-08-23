using Refit;
using SchoolAdmissions.Core.DTOs;

namespace SchoolAdmissions.IntegrationTests.Clients;

public interface IHealthApiClient
{
    [Get("/health")]
    Task<ApiResponse<HealthCheckResponse>> GetHealthAsync(CancellationToken cancellationToken = default);
}
