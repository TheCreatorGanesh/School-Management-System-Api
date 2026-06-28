using Refit;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Core.DTOs.Admission;

namespace SchoolAdmissions.IntegrationTests.Clients;

/// <summary>
/// Strongly-typed Refit HTTP client for the School Admissions API.
/// </summary>
public interface IAdmissionsApiClient
{
    /// <summary>GET /health — Application health check.</summary>
    [Get("/health")]
    Task<ApiResponse<HealthCheckResponse>> GetHealthAsync(CancellationToken ct = default);

    // ── New API Endpoints (v1) ────────────────────────────────────────────────

    [Post("/api/v1/auth/login")]
    Task<ApiResponse<LoginResponse>> LoginAsync([Body] LoginRequest request, CancellationToken ct = default);

    [Post("/api/v1/auth/logout")]
    Task<ApiResponse<LogoutResponse>> LogoutAsync([Header("Authorization")] string authorization, CancellationToken ct = default);

    [Post("/api/admissions/register")]
    Task<ApiResponse<StudentRegistrationResponse>> RegisterStudentAsync([Header("Authorization")] string authorization, [Body] StudentRegistrationRequest request, CancellationToken ct = default);

    [Post("/api/v1/faculty/onboard")]
    Task<ApiResponse<FacultyOnboardingResponse>> OnboardFacultyAsync([Header("Authorization")] string authorization, [Body] FacultyOnboardingRequest request, CancellationToken ct = default);

    [Get("/api/v1/profile")]
    Task<ApiResponse<UserProfile>> GetProfileAsync([Header("Authorization")] string authorization, CancellationToken ct = default);

    [Put("/api/v1/profile")]
    Task<ApiResponse<UserProfile>> UpdateProfileAsync([Header("Authorization")] string authorization, [Body] ProfileUpdateRequest request, CancellationToken ct = default);

    [Get("/api/v1/profile/classes")]
    Task<ApiResponse<List<AssignedClass>>> GetClassesAsync([Header("Authorization")] string authorization, CancellationToken ct = default);

    [Post("/api/v1/profile/classes/request")]
    Task<ApiResponse<RequestClassAssignmentResponse>> RequestClassAsync([Header("Authorization")] string authorization, [Body] RequestClassAssignmentRequest request, CancellationToken ct = default);

    [Get("/api/v1/profile/notifications")]
    Task<ApiResponse<NotificationSettings>> GetNotificationSettingsAsync([Header("Authorization")] string authorization, CancellationToken ct = default);

    [Put("/api/v1/profile/notifications")]
    Task<ApiResponse<NotificationSettings>> UpdateNotificationSettingsAsync([Header("Authorization")] string authorization, [Body] NotificationSettings request, CancellationToken ct = default);

    [Get("/api/v1/search")]
    Task<ApiResponse<DashboardSearchResult>> SearchAsync([Header("Authorization")] string authorization, [Query] string q, CancellationToken ct = default);

    [Get("/api/v1/notifications")]
    Task<ApiResponse<List<NotificationItem>>> GetNotificationsAsync([Header("Authorization")] string authorization, CancellationToken ct = default);
}
