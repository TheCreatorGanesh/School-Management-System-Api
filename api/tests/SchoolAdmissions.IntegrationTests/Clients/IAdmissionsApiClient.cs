using Refit;
using SchoolAdmissions.Core.DTOs.Admission;

namespace SchoolAdmissions.IntegrationTests.Clients;

public interface IAdmissionsApiClient
{
    [Post("/api/admissions/register")]
    Task<ApiResponse<StudentRegistrationResponse>> RegisterStudentAsync([Body] StudentRegistrationRequest request, CancellationToken cancellationToken = default);
}
