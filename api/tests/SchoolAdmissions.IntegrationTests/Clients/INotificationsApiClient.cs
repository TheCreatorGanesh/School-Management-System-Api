using Refit;
using SchoolAdmissions.Core.DTOs;

namespace SchoolAdmissions.IntegrationTests.Clients;

public interface INotificationsApiClient
{
    [Get("/api/v1/notifications")]
    Task<ApiResponse<List<NotificationItem>>> GetNotificationsAsync(CancellationToken cancellationToken = default);
}
