using Refit;
using SchoolAdmissions.Core.DTOs;

namespace SchoolAdmissions.IntegrationTests.Clients;

public interface ISearchApiClient
{
    [Get("/api/v1/search")]
    Task<ApiResponse<DashboardSearchResult>> SearchAsync([Query] string q, CancellationToken cancellationToken = default);
}
