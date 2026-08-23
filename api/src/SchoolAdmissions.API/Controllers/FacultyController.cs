using System;
using System.Threading;
using System.Threading.Tasks;
using EventFlow;
using EventFlow.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Application.Queries;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Core.Identities;
using SchoolAdmissions.Core.Utilities;

namespace SchoolAdmissions.API.Controllers;

/// <summary>
/// Controller for managing faculty onboarding and related school operations.
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/faculty")]
[Produces("application/json")]
public sealed class FacultyController(
    ICommandBus commandBus,
    IQueryProcessor queryProcessor,
    ILogger<FacultyController> logger
) : ControllerBase
{
    /// <summary>
    /// Onboard a new faculty member.
    /// </summary>
    /// <remarks>
    /// Processes onboarding details, generates a unique employee ID and staff username, 
    /// hashes a default password, and creates the faculty record in the system.
    /// </remarks>
    /// <param name="request">The faculty onboarding request details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="201">Faculty member successfully onboarded, returning generated employee details.</response>
    /// <response code="400">Invalid onboarding details provided.</response>
    /// <response code="401">Unauthorized / Missing or invalid token.</response>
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

    /// <summary>
    /// Retrieve list of teachers/faculty for the registry.
    /// </summary>
    /// <remarks>
    /// Returns a paginated, filterable, and searchable list of teaching staff.
    /// </remarks>
    /// <param name="page">Page number for pagination (default: 1).</param>
    /// <param name="limit">Number of records per page (default: 8).</param>
    /// <param name="status">Filter teachers by status (Active, Onboarding, On Leave).</param>
    /// <param name="department">Filter teachers by department (Mathematics, Science, Humanities).</param>
    /// <param name="search">Search term to filter by name, email, role, or employee ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">A list of teachers and pagination metadata.</response>
    /// <response code="401">Unauthorized / Missing or invalid token.</response>
    [HttpGet]
    [ProducesResponseType(typeof(TeacherRegistryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetTeachers(
        [FromQuery] int page = 1,
        [FromQuery] int limit = 8,
        [FromQuery] string? status = null,
        [FromQuery] string? department = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Fetching teacher registry. Page: {Page}, Limit: {Limit}, Status: {Status}, Department: {Department}, Search: {Search}",
            page, limit, status, department, search);

        var query = new GetTeachersQuery(page, limit, status, department, search);
        var result = await queryProcessor.ProcessAsync(query, cancellationToken);

        return Ok(result);
    }
}
