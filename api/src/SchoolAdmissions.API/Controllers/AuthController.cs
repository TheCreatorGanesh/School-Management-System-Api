using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EventFlow.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using SchoolAdmissions.Application.Queries;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Core.Utilities;

namespace SchoolAdmissions.API.Controllers;

/// <summary>
/// Controller handling staff authentication and session management.
/// </summary>
[ApiController]
[Route("api/v1/auth")]
[Produces("application/json")]
public sealed class AuthController(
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
            Expires = DateTime.UtcNow.AddDays(request.RememberMe ? 7 : 1),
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
                LastLoginIp = staff.LastLoginIp ?? HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1"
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
}
