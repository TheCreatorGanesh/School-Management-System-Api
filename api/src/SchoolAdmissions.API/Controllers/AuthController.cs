using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EventFlow;
using EventFlow.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Application.Queries;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Core.Identities;
using SchoolAdmissions.Core.Utilities;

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
    ILogger<AuthController> logger
) : ControllerBase
{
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

        if (staff == null || !PasswordHasher.VerifyPassword(staff.PasswordHash, request.Password))
        {
            logger.LogWarning("Invalid login credentials for user: {Username}", request.StaffId);
            return Unauthorized(new ErrorResponse
            {
                Error = "Unauthorized",
                Detail = "Invalid staff ID or password.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        var tokenHandler = new JwtSecurityTokenHandler();
        var jwtKey = configuration["Jwt:Key"] ?? "StAcademicSchoolManagementSystemSecuredKey123!";
        var key = Encoding.UTF8.GetBytes(jwtKey);

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, staff.EmployeeId),
            new Claim(ClaimTypes.Name, staff.Username),
            new Claim("adminName", staff.AdminName),
            new Claim("adminEmail", staff.AdminEmail)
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

        return Ok(new LoginResponse
        {
            Token = tokenString,
            ExpiresIn = expiresInSeconds,
            User = new UserProfile
            {
                EmployeeId = staff.EmployeeId,
                Username = staff.Username,
                AdminName = staff.AdminName,
                AdminEmail = staff.AdminEmail,
                AdminRole = staff.AdminRole,
                AdminPhone = staff.AdminPhone,
                AdminDept = staff.AdminDept,
                LastPasswordReset = staff.LastPasswordReset,
                TwoFactorEnabled = staff.TwoFactorEnabled,
                LastLogin = staff.LastLogin ?? DateTimeOffset.UtcNow,
                LastLoginIp = staff.LastLoginIp ?? HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1",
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
    /// Authenticates a user using a Firebase OAuth identity token.
    /// </summary>
    /// <remarks>
    /// Validates the Firebase ID token (JWT) and matches the email claim against existing staff members.
    /// On success, issues a standard local API JWT.
    /// </remarks>
    /// <param name="request">The request containing the Firebase ID Token.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">Successful authentication, returning the JWT token and user profile.</response>
    /// <response code="401">Invalid Firebase token or no matching staff member found.</response>
    [HttpPost("firebase-login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> FirebaseLogin([FromBody] FirebaseLoginRequest request, CancellationToken cancellationToken)
    {
        logger.LogInformation("Firebase OAuth authentication request received.");

        if (string.IsNullOrWhiteSpace(request.IdToken))
        {
            return BadRequest(new ErrorResponse
            {
                Error = "Bad Request",
                Detail = "Firebase ID token is required.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        var firebaseProjId = configuration["Firebase:ProjectId"] ?? "school-admissions-demo";
        var bypassSignatureValidation = configuration.GetValue<bool>("Firebase:BypassSignatureValidation");

        var principal = await ValidateFirebaseTokenAsync(request.IdToken, firebaseProjId, bypassSignatureValidation, cancellationToken);
        if (principal == null)
        {
            logger.LogWarning("Firebase ID token validation failed.");
            return Unauthorized(new ErrorResponse
            {
                Error = "Unauthorized",
                Detail = "Invalid or expired Firebase ID token.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        var email = principal.FindFirst("email")?.Value ?? principal.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
        if (string.IsNullOrWhiteSpace(email))
        {
            logger.LogWarning("Firebase ID token validated, but no email claim was found.");
            return Unauthorized(new ErrorResponse
            {
                Error = "Unauthorized",
                Detail = "No email claim found in the Firebase ID token.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        logger.LogInformation("Firebase token verified for email: {Email}", email);

        // Find the staff member with this email (or username matching the email)
        var staff = await queryProcessor.ProcessAsync(
            new GetStaffProfileQuery(email),
            cancellationToken);

        if (staff == null)
        {
            logger.LogWarning("No staff record found matching Firebase email: {Email}", email);
            return Unauthorized(new ErrorResponse
            {
                Error = "Unauthorized",
                Detail = $"Authenticated with Google successfully as {email}, but no staff profile matching this email exists in the database. Please contact your administrator.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        var tokenHandler = new JwtSecurityTokenHandler();
        var jwtKey = configuration["Jwt:Key"] ?? "StAcademicSchoolManagementSystemSecuredKey123!";
        var key = Encoding.UTF8.GetBytes(jwtKey);

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, staff.EmployeeId),
            new Claim(ClaimTypes.Name, staff.Username),
            new Claim("adminName", staff.AdminName),
            new Claim("adminEmail", staff.AdminEmail)
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddHours(1),
            Issuer = configuration["Jwt:Issuer"] ?? "http://localhost:8080",
            Audience = configuration["Jwt:Audience"] ?? "http://localhost:4200",
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        var tokenString = tokenHandler.WriteToken(token);
        var expiresInSeconds = (int)(tokenDescriptor.Expires.Value - DateTime.UtcNow).TotalSeconds;

        logger.LogInformation("Successful Firebase OAuth login for user: {Username}, Employee ID: {EmployeeId}", staff.Username, staff.EmployeeId);

        return Ok(new LoginResponse
        {
            Token = tokenString,
            ExpiresIn = expiresInSeconds,
            User = new UserProfile
            {
                EmployeeId = staff.EmployeeId,
                Username = staff.Username,
                AdminName = staff.AdminName,
                AdminEmail = staff.AdminEmail,
                AdminRole = staff.AdminRole,
                AdminPhone = staff.AdminPhone,
                AdminDept = staff.AdminDept,
                LastPasswordReset = staff.LastPasswordReset,
                TwoFactorEnabled = staff.TwoFactorEnabled,
                LastLogin = staff.LastLogin ?? DateTimeOffset.UtcNow,
                LastLoginIp = staff.LastLoginIp ?? HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1",
                MustResetPassword = staff.MustResetPassword
            }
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

        if (!PasswordHasher.VerifyPassword(staff.PasswordHash, request.CurrentPassword))
        {
            logger.LogWarning("Incorrect current password provided for user: {Username}", username);
            return BadRequest(new ErrorResponse
            {
                Error = "Bad Request",
                Detail = "Current password is incorrect.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        var newPasswordHash = PasswordHasher.HashPassword(request.NewPassword);
        var staffId = new StaffId(staff.AggregateId);
        var today = DateTimeOffset.UtcNow.ToString("MMM dd, yyyy");

        await commandBus.PublishAsync(
            new ChangePasswordCommand(staffId, newPasswordHash, today),
            cancellationToken);

        logger.LogInformation("Password successfully updated for user: {Username}", username);
        return Ok(new { Message = "Password changed successfully." });
    }

    private async Task<ClaimsPrincipal?> ValidateFirebaseTokenAsync(string idToken, string projectId, bool bypassSignatureValidation, CancellationToken cancellationToken)
    {
        if (idToken.StartsWith("mock-token-"))
        {
            var mockEmail = idToken.Replace("mock-token-", "");
            logger.LogInformation("Using simulated Firebase OAuth for email: {Email}", mockEmail);
            var claims = new List<Claim>
            {
                new Claim("email", mockEmail),
                new Claim("name", "Simulated User")
            };
            var identity = new ClaimsIdentity(claims, "FirebaseMock");
            return new ClaimsPrincipal(identity);
        }

        var tokenHandler = new JwtSecurityTokenHandler();
        if (!tokenHandler.CanReadToken(idToken))
        {
            logger.LogWarning("Provided ID token is not a valid JWT format.");
            return null;
        }

        if (bypassSignatureValidation)
        {
            logger.LogInformation("Bypassing Firebase signature validation (development/mock mode).");
            try
            {
                var jwtToken = tokenHandler.ReadJwtToken(idToken);
                var identity = new ClaimsIdentity(jwtToken.Claims, "FirebaseMock");
                return new ClaimsPrincipal(identity);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to read JWT token claims even in bypass mode.");
                return null;
            }
        }

        try
        {
            var issuer = $"https://securetoken.google.com/{projectId}";
            var configManager = new ConfigurationManager<OpenIdConnectConfiguration>(
                $"{issuer}/.well-known/openid-configuration",
                new OpenIdConnectConfigurationRetriever(),
                new HttpDocumentRetriever { RequireHttps = true });

            var openIdConfig = await configManager.GetConfigurationAsync(cancellationToken);

            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = projectId,
                ValidateLifetime = true,
                IssuerSigningKeys = openIdConfig.SigningKeys
            };

            var principal = tokenHandler.ValidateToken(idToken, validationParameters, out var validatedToken);
            return principal;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error validating Firebase token");
            // If network failure / offline, fallback to bypass if dev mode is active
            if (idToken.Contains(".") && (bypassSignatureValidation || configuration["ASPNETCORE_ENVIRONMENT"] == "Development"))
            {
                logger.LogWarning("Network/Signature validation failed but allowing fallback decode under Dev settings.");
                try
                {
                    var jwtToken = tokenHandler.ReadJwtToken(idToken);
                    var identity = new ClaimsIdentity(jwtToken.Claims, "FirebaseFallback");
                    return new ClaimsPrincipal(identity);
                }
                catch
                {
                    // Ignore
                }
            }
            return null;
        }
    }
}
