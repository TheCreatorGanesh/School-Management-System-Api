using Refit;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Application.Queries;
using SchoolAdmissions.Application.ReadModels;
using SchoolAdmissions.Core.DTOs.Admission;

namespace SchoolAdmissions.IntegrationTests.Clients;

/// <summary>
/// Strongly-typed Refit HTTP client for the School Admissions API.
///
/// Refit generates the implementation at compile-time based on these method
/// signatures and their attributes. Each method maps 1:1 to an API endpoint.
///
/// Usage:
/// <code>
///   var client = RestService.For&lt;IAdmissionsApiClient&gt;(httpClient);
///   var response = await client.StartAdmissionAsync(request);
///   response.IsSuccessStatusCode.Should().BeTrue();
/// </code>
/// </summary>
public interface IAdmissionsApiClient
{
    /// <summary>POST /api/admissions/start — Start a new admission application.</summary>
    [Post("/api/admissions/start")]
    Task<ApiResponse<StartAdmissionResponse>> StartAdmissionAsync(
        [Body] StartAdmissionRequest request,
        CancellationToken ct = default);

    /// <summary>POST /api/admissions/{id}/guardian — Add a guardian contact.</summary>
    [Post("/api/admissions/{id}/guardian")]
    Task<ApiResponse<AddGuardianResponse>> AddGuardianAsync(
        string id,
        [Body] AddGuardianRequest request,
        CancellationToken ct = default);

    /// <summary>POST /api/admissions/{id}/submit — Submit for school review.</summary>
    [Post("/api/admissions/{id}/submit")]
    Task<ApiResponse<SubmitAdmissionResponse>> SubmitAdmissionAsync(
        string id,
        CancellationToken ct = default);

    /// <summary>POST /api/admissions/{id}/review — Move application to active review.</summary>
    [Post("/api/admissions/{id}/review")]
    Task<ApiResponse<StartReviewResponse>> StartReviewAsync(
        string id,
        [Body] StartReviewRequest request,
        CancellationToken ct = default);

    /// <summary>POST /api/admissions/{id}/approve — Approve the application (terminal).</summary>
    [Post("/api/admissions/{id}/approve")]
    Task<ApiResponse<DecisionResponse>> ApproveAdmissionAsync(
        string id,
        [Body] ApproveAdmissionRequest request,
        CancellationToken ct = default);

    /// <summary>POST /api/admissions/{id}/reject — Reject the application (terminal).</summary>
    [Post("/api/admissions/{id}/reject")]
    Task<ApiResponse<DecisionResponse>> RejectAdmissionAsync(
        string id,
        [Body] RejectAdmissionRequest request,
        CancellationToken ct = default);

    /// <summary>GET /api/admissions — Paginated admission read-model snapshots.</summary>
    [Get("/api/admissions")]
    Task<ApiResponse<PagedAdmissionsResult>> GetAllAdmissionsAsync(
        [Query] int pageNumber = 1,
        [Query] int pageCount = 20,
        CancellationToken ct = default);

    /// <summary>GET /api/admissions/{id} — Fetch the read-model snapshot.</summary>
    [Get("/api/admissions/{id}")]
    Task<ApiResponse<AdmissionReadModel>> GetAdmissionAsync(
        string id,
        CancellationToken ct = default);

    /// <summary>GET /health — Application health check.</summary>
    [Get("/health")]
    Task<ApiResponse<HealthCheckResponse>> GetHealthAsync(CancellationToken ct = default);
}
