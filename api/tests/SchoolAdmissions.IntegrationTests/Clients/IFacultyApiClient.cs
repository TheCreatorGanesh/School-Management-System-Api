using System.Threading;
using System.Threading.Tasks;
using Refit;
using SchoolAdmissions.Core.DTOs;

namespace SchoolAdmissions.IntegrationTests.Clients;

public interface IFacultyApiClient
{
    [Post("/api/v1/faculty/onboard")]
    Task<ApiResponse<FacultyOnboardingResponse>> OnboardAsync([Body] FacultyOnboardingRequest request, CancellationToken cancellationToken = default);

    [Get("/api/v1/faculty")]
    Task<ApiResponse<TeacherRegistryResponse>> GetTeachersAsync(
        [Query] int? page = null,
        [Query] int? limit = null,
        [Query] string? status = null,
        [Query] string? department = null,
        [Query] string? search = null,
        CancellationToken cancellationToken = default);
}
