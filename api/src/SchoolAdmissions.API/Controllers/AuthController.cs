using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Net.Http;
using System.Net.Http.Json;
using EventFlow;
using EventFlow.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Application.Queries;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Core.Identities;

namespace SchoolAdmissions.API.Controllers;

/// <summary>
/// Controller handling staff authentication and session management.
/// </summary>
[ApiController]
[Route("api/v1/auth")]
[Produces("application/json")]
public sealed class AuthController(
    ICommandBus commandBus,
    IQueryProcessor queryProcessor,
    IConfiguration configuration,
    IHttpClientFactory httpClientFactory,
    ILogger<AuthController> logger
) : ControllerBase
{
    private sealed class FirebaseSignInResponse
    {
        [System.Text.Json.Serialization.JsonPropertyName("idToken")]
        public string IdToken { get; set; } = string.Empty;
    }

    /// <summary>
    /// Authenticates a staff member and generates a JWT.
    /// </summary>
    /// <remarks>
    /// Validates the provided staff ID and password. On success, returns a JWT token 
    /// along with the user's profile information.
    /// </remarks>
    /// <param name="request">The login request containing credentials.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">Successful authentication, returning the JWT token and user profile.</response>
    /// <response code="401">Invalid staff ID or password.</response>
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        logger.LogInformation("Authentication request received for user: {Username}", request.StaffId);

        var staff = await queryProcessor.ProcessAsync(
            new GetStaffProfileQuery(request.StaffId),
            cancellationToken);

        if (staff == null)
        {
            logger.LogWarning("Staff profile not found for user: {Username}", request.StaffId);
            return Unauthorized(new ErrorResponse
            {
                Error = "Unauthorized",
                Detail = "Invalid staff ID or password.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        var bypassSignatureValidation = configuration.GetValue<bool>("Firebase:BypassSignatureValidation");

        if (!bypassSignatureValidation)
        {
            var client = httpClientFactory.CreateClient();
            var apiKey = configuration["Firebase:ApiKey"];
            var response = await client.PostAsJsonAsync(
                $"https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key={apiKey}",
                new
                {
                    email = staff.Email,
                    password = request.Password,
                    returnSecureToken = true
                },
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Firebase authentication failed for email: {Email}", staff.Email);
                return Unauthorized(new ErrorResponse
                {
                    Error = "Unauthorized",
                    Detail = "Invalid staff ID or password.",
                    TraceId = HttpContext.TraceIdentifier
                });
            }
            logger.LogInformation("Firebase authentication succeeded for email: {Email}", staff.Email);
        }
        else
        {
            logger.LogInformation("Bypassing Firebase authentication (development/mock mode) for user: {Username}", request.StaffId);
        }

        var tokenHandler = new JwtSecurityTokenHandler();
        var jwtKey = configuration["Jwt:Key"] ?? "StAcademicSchoolManagementSystemSecuredKey123!";
        var key = Encoding.UTF8.GetBytes(jwtKey);

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, staff.EmployeeId),
            new Claim(ClaimTypes.Name, staff.Username),
            new Claim("name", staff.Name),
            new Claim("email", staff.Email)
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddHours(request.RememberMe ? 168 : 1),
            Issuer = configuration["Jwt:Issuer"] ?? "http://localhost:8080",
            Audience = configuration["Jwt:Audience"] ?? "http://localhost:4200",
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        var tokenString = tokenHandler.WriteToken(token);
        var expiresInSeconds = (int)(tokenDescriptor.Expires.Value - DateTime.UtcNow).TotalSeconds;

        logger.LogInformation("Successful login for user: {Username}, Employee ID: {EmployeeId}", staff.Username, staff.EmployeeId);

        var loginTime = DateTimeOffset.UtcNow;
        var loginIp = HttpContext.Connection.RemoteIpAddress?.ToString();

        await commandBus.PublishAsync(
            new RecordStaffLoginCommand(new StaffId(staff.AggregateId), loginTime, loginIp),
            cancellationToken);

        return Ok(new LoginResponse
        {
            Token = tokenString,
            ExpiresIn = expiresInSeconds,
            User = new UserProfile
            {
                EmployeeId = staff.EmployeeId,
                Username = staff.Username,
                Name = staff.Name,
                Email = staff.Email,
                Role = staff.Role,
                Phone = staff.Phone,
                Dept = staff.Dept,
                LastPasswordReset = staff.LastPasswordReset,
                TwoFactorEnabled = staff.TwoFactorEnabled,
                LastLogin = loginTime,
                LastLoginIp = loginIp,
                MustResetPassword = staff.MustResetPassword
            }
        });
    }

    /// <summary>
    /// Invalidate the current session / log out.
    /// </summary>
    /// <remarks>
    /// Logs out the user and invalidates the session. Since authentication is token-based (JWT), 
    /// the client should discard the token upon receiving a successful logout response.
    /// </remarks>
    /// <response code="200">Successfully logged out.</response>
    /// <response code="401">Unauthorized / Invalid token.</response>
    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(typeof(LogoutResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public IActionResult Logout()
    {
        return Ok(new LogoutResponse
        {
            Message = "Logged out successfully"
        });
    }

    /// <summary>
    /// Updates the password of the currently authenticated staff member.
    /// </summary>
    /// <param name="request">The change password request containing current and new password.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">Password successfully updated.</response>
    /// <response code="400">Invalid password parameters or incorrect current password.</response>
    /// <response code="401">Unauthorized.</response>
    [Authorize]
    [HttpPost("change-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var username = User.Identity?.Name ?? throw new InvalidOperationException("User identity not found.");
        logger.LogInformation("Password change request received for user: {Username}", username);

        var staff = await queryProcessor.ProcessAsync(
            new GetStaffProfileQuery(username),
            cancellationToken);

        if (staff == null)
        {
            return NotFound(new ErrorResponse
            {
                Error = "Not Found",
                Detail = "Staff profile not found.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        var bypassSignatureValidation = configuration.GetValue<bool>("Firebase:BypassSignatureValidation");

        if (!bypassSignatureValidation)
        {
            var client = httpClientFactory.CreateClient();
            var apiKey = configuration["Firebase:ApiKey"];

            var signInResponse = await client.PostAsJsonAsync(
                $"https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key={apiKey}",
                new
                {
                    email = staff.Email,
                    password = request.CurrentPassword,
                    returnSecureToken = true
                },
                cancellationToken);

            if (!signInResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Incorrect current password provided for user: {Username}", username);
                return BadRequest(new ErrorResponse
                {
                    Error = "Bad Request",
                    Detail = "Current password is incorrect.",
                    TraceId = HttpContext.TraceIdentifier
                });
            }

            var signInData = await signInResponse.Content.ReadFromJsonAsync<FirebaseSignInResponse>(cancellationToken: cancellationToken);
            var idToken = signInData?.IdToken;

            var updateResponse = await client.PostAsJsonAsync(
                $"https://identitytoolkit.googleapis.com/v1/accounts:update?key={apiKey}",
                new
                {
                    idToken = idToken,
                    password = request.NewPassword,
                    returnSecureToken = true
                },
                cancellationToken);

            if (!updateResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Failed to update password in Firebase for user: {Username}", username);
                return BadRequest(new ErrorResponse
                {
                    Error = "Bad Request",
                    Detail = "Failed to update password in Firebase.",
                    TraceId = HttpContext.TraceIdentifier
                });
            }
            logger.LogInformation("Firebase password successfully updated for user: {Username}", username);
        }
        else
        {
            logger.LogInformation("Bypassing Firebase password update (development/mock mode) for user: {Username}", username);
        }

        var staffId = new StaffId(staff.AggregateId);
        var today = DateTimeOffset.UtcNow.ToString("MMM dd, yyyy");

        await commandBus.PublishAsync(
            new ChangePasswordCommand(staffId, today),
            cancellationToken);

        logger.LogInformation("Password successfully updated for user: {Username}", username);
        return Ok(new { Message = "Password changed successfully." });
    }

    private sealed class FirebaseResetPasswordResponse
    {
        [System.Text.Json.Serialization.JsonPropertyName("email")]
        public string? Email { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("requestType")]
        public string? RequestType { get; set; }
    }

    /// <summary>
    /// Initiates the password reset flow by sending a reset link/code to the staff email.
    /// </summary>
    /// <param name="request">The forgot password request with email or staff ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">Password reset process initiated.</response>
    /// <response code="400">Invalid request payload.</response>
    [HttpPost("forgot-password")]
    [ProducesResponseType(typeof(ForgotPasswordResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        logger.LogInformation("Password reset requested for identifier: {Identifier}", request.EmailOrStaffId);

        var staff = await queryProcessor.ProcessAsync(
            new GetStaffProfileQuery(request.EmailOrStaffId),
            cancellationToken);

        if (staff != null)
        {
            var bypassSignatureValidation = configuration.GetValue<bool>("Firebase:BypassSignatureValidation");

            if (!bypassSignatureValidation)
            {
                var client = httpClientFactory.CreateClient();
                var apiKey = configuration["Firebase:ApiKey"];

                var response = await client.PostAsJsonAsync(
                    $"https://identitytoolkit.googleapis.com/v1/accounts:sendOobCode?key={apiKey}",
                    new
                    {
                        requestType = "PASSWORD_RESET",
                        email = staff.Email
                    },
                    cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    logger.LogWarning("Firebase send password reset email failed for email: {Email}", staff.Email);
                }
                else
                {
                    logger.LogInformation("Firebase password reset email successfully dispatched for email: {Email}", staff.Email);
                }
            }
            else
            {
                logger.LogInformation("Bypassing Firebase password reset email dispatch (development/mock mode) for email: {Email}", staff.Email);
            }
        }
        else
        {
            logger.LogInformation("Staff profile not found for password reset identifier: {Identifier}. Suppressing error to prevent enumeration.", request.EmailOrStaffId);
        }

        return Ok(new ForgotPasswordResponse
        {
            Message = "If an account with that email or staff ID exists, a password reset link has been sent to the registered email address."
        });
    }

    /// <summary>
    /// Completes the password reset process using the reset verification token.
    /// </summary>
    /// <param name="request">The reset password request with token and new password.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">Password successfully reset.</response>
    /// <response code="400">Invalid or expired reset token, or weak password.</response>
    [HttpPost("reset-password")]
    [ProducesResponseType(typeof(ResetPasswordResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        logger.LogInformation("Finalizing password reset with token.");

        var bypassSignatureValidation = configuration.GetValue<bool>("Firebase:BypassSignatureValidation");
        string? targetEmail = request.EmailOrStaffId;

        if (!bypassSignatureValidation)
        {
            var client = httpClientFactory.CreateClient();
            var apiKey = configuration["Firebase:ApiKey"];

            var resetResponse = await client.PostAsJsonAsync(
                $"https://identitytoolkit.googleapis.com/v1/accounts:resetPassword?key={apiKey}",
                new
                {
                    oobCode = request.Token,
                    newPassword = request.NewPassword
                },
                cancellationToken);

            if (!resetResponse.IsSuccessStatusCode)
            {
                logger.LogWarning("Firebase password reset confirmation failed for token.");
                return BadRequest(new ErrorResponse
                {
                    Error = "Bad Request",
                    Detail = "Invalid or expired password reset token.",
                    TraceId = HttpContext.TraceIdentifier
                });
            }

            var resetData = await resetResponse.Content.ReadFromJsonAsync<FirebaseResetPasswordResponse>(cancellationToken: cancellationToken);
            if (!string.IsNullOrWhiteSpace(resetData?.Email))
            {
                targetEmail = resetData.Email;
            }
        }
        else
        {
            logger.LogInformation("Bypassing Firebase reset password (development/mock mode).");
        }

        if (!string.IsNullOrWhiteSpace(targetEmail))
        {
            var staff = await queryProcessor.ProcessAsync(
                new GetStaffProfileQuery(targetEmail),
                cancellationToken);

            if (staff != null)
            {
                var staffId = new StaffId(staff.AggregateId);
                var today = DateTimeOffset.UtcNow.ToString("MMM dd, yyyy");

                await commandBus.PublishAsync(
                    new ChangePasswordCommand(staffId, today),
                    cancellationToken);

                logger.LogInformation("Password reset updated in staff read model for user: {Username}", staff.Username);
            }
        }

        return Ok(new ResetPasswordResponse
        {
            Message = "Password has been successfully reset. You may now log in with your new password."
        });
    }
}

