using Refit;
using SchoolAdmissions.Core.DTOs;

namespace SchoolAdmissions.IntegrationTests.Clients;

public interface IProfileApiClient
{
    [Get("/api/v1/profile")]
    Task<ApiResponse<UserProfile>> GetProfileAsync(CancellationToken cancellationToken = default);

    [Put("/api/v1/profile")]
    Task<ApiResponse<UserProfile>> UpdateProfileAsync([Body] ProfileUpdateRequest request, CancellationToken cancellationToken = default);

    [Get("/api/v1/profile/classes")]
    Task<ApiResponse<List<AssignedClass>>> GetClassesAsync(CancellationToken cancellationToken = default);

    [Post("/api/v1/profile/classes/request")]
    Task<ApiResponse<RequestClassAssignmentResponse>> RequestClassAsync([Body] RequestClassAssignmentRequest request, CancellationToken cancellationToken = default);

    [Get("/api/v1/profile/notifications")]
    Task<ApiResponse<NotificationSettings>> GetNotificationSettingsAsync(CancellationToken cancellationToken = default);

    [Put("/api/v1/profile/notifications")]
    Task<ApiResponse<NotificationSettings>> UpdateNotificationSettingsAsync([Body] NotificationSettings request, CancellationToken cancellationToken = default);
}
