using System.Threading;
using System.Threading.Tasks;
using Refit;
using SchoolAdmissions.Core.DTOs;

namespace SchoolAdmissions.IntegrationTests.Clients;

public interface IStudentsApiClient
{
    [Get("/api/v1/students")]
    Task<ApiResponse<StudentRegistryResponse>> GetStudentsAsync(
        [Query] int? page = null,
        [Query] int? limit = null,
        [Query] string? status = null,
        [Query] string? search = null,
        CancellationToken cancellationToken = default);

    [Get("/api/v1/students/{studentId}")]
    Task<ApiResponse<StudentDetails>> GetStudentDetailsAsync(
        string studentId,
        CancellationToken cancellationToken = default);
}
