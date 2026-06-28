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

[ApiController]
[Route("api/v1/auth")]
[Produces("application/json")]
public sealed class AuthController(
    IQueryProcessor queryProcessor,
    IConfiguration configuration,
    ILogger<AuthController> logger
) : ControllerBase
{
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
