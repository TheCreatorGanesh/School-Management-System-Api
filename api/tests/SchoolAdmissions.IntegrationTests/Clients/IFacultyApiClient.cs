using Refit;
using SchoolAdmissions.Core.DTOs;

namespace SchoolAdmissions.IntegrationTests.Clients;

public interface IFacultyApiClient
{
    [Post("/api/v1/faculty/onboard")]
    Task<ApiResponse<FacultyOnboardingResponse>> OnboardAsync([Body] FacultyOnboardingRequest request, CancellationToken cancellationToken = default);
}
