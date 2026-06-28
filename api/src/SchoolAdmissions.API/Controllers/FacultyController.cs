using EventFlow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Core.Identities;
using SchoolAdmissions.Core.Utilities;

namespace SchoolAdmissions.API.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/faculty")]
[Produces("application/json")]
public sealed class FacultyController(
    ICommandBus commandBus,
    ILogger<FacultyController> logger
) : ControllerBase
{
    [HttpPost("onboard")]
    [ProducesResponseType(typeof(FacultyOnboardingResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Onboard([FromBody] FacultyOnboardingRequest request, CancellationToken cancellationToken)
    {
        logger.LogInformation("Faculty onboarding requested for: {TeacherName} ({TeacherEmail})", request.TeacherName, request.TeacherEmail);

        try
        {
            // Generate Employee ID: e.g. EDU-2026-X
            var random = new Random();
            var employeeId = $"EDU-2026-{random.Next(1000, 9999)}";

            // Generate Username: e.g. jsmith_staff from "Jane Smith"
            var cleanName = request.TeacherName.Trim().ToLowerInvariant();
            var parts = cleanName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var username = parts.Length >= 2 
                ? $"{parts[0][0]}{parts[^1]}_staff" 
                : $"{cleanName}_staff";

            var defaultPasswordHash = PasswordHasher.HashPassword("securePassword123");
            var staffId = StaffId.New;

            var createCommand = new CreateStaffCommand(
                staffId,
                employeeId: employeeId,
                username: username,
                passwordHash: defaultPasswordHash,
                adminName: request.TeacherName,
                adminEmail: request.TeacherEmail,
                adminRole: request.TeacherRole,
                adminPhone: request.ContactNumber ?? string.Empty,
                adminDept: request.TeacherDept,
                twoFactorEnabled: false,
                lastPasswordReset: DateTimeOffset.UtcNow.ToString("MMM dd, yyyy"),
                professionalBio: request.ProfessionalBio,
                photoUrl: request.PhotoUrl,
                status: "Active",
                onboardedAt: DateTimeOffset.UtcNow
            );

            await commandBus.PublishAsync(createCommand, cancellationToken);

            logger.LogInformation("Faculty onboarded successfully. StaffId: {StaffId}, Username: {Username}", employeeId, username);

            return Created("", new FacultyOnboardingResponse
            {
                StaffId = employeeId,
                OnboardingStatus = "Active",
                OnboardedAt = createCommand.OnboardedAt
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred during faculty onboarding.");
            return BadRequest(new ErrorResponse
            {
                Error = "Bad Request",
                Detail = ex.Message,
                TraceId = HttpContext.TraceIdentifier
            });
        }
    }
}
