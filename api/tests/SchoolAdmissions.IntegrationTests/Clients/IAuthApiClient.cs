using Refit;
using SchoolAdmissions.Core.DTOs;

namespace SchoolAdmissions.IntegrationTests.Clients;

public interface IAuthApiClient
{
    [Post("/api/v1/auth/login")]
    Task<ApiResponse<LoginResponse>> LoginAsync([Body] LoginRequest request, CancellationToken cancellationToken = default);

    [Post("/api/v1/auth/logout")]
    Task<ApiResponse<LogoutResponse>> LogoutAsync(CancellationToken cancellationToken = default);

    [Post("/api/v1/auth/forgot-password")]
    Task<ApiResponse<ForgotPasswordResponse>> ForgotPasswordAsync([Body] ForgotPasswordRequest request, CancellationToken cancellationToken = default);

    [Post("/api/v1/auth/reset-password")]
    Task<ApiResponse<ResetPasswordResponse>> ResetPasswordAsync([Body] ResetPasswordRequest request, CancellationToken cancellationToken = default);
}

