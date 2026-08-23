using System.Security.Claims;
using EventFlow;
using EventFlow.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Application.Queries;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Core.Identities;

namespace SchoolAdmissions.API.Controllers;

/// <summary>
/// Controller for managing staff user profiles, assigned classes, and preferences.
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/profile")]
[Produces("application/json")]
public sealed class ProfileController(
    ICommandBus commandBus,
    IQueryProcessor queryProcessor,
    ILogger<ProfileController> logger
) : ControllerBase
{
    private string GetCurrentUsername() =>
        User.Identity?.Name ?? throw new InvalidOperationException("User identity not found.");

    private string GetCurrentEmployeeId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new InvalidOperationException("Employee ID claim not found.");

    /// <summary>
    /// Retrieve the profile of the current logged-in staff member.
    /// </summary>
    /// <remarks>
    /// Gets detailed profile information of the currently authenticated staff member using their username from the security claims.
    /// </remarks>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The profile details of the staff member.</response>
    /// <response code="401">Unauthorized / Missing or invalid token.</response>
    /// <response code="404">Profile not found.</response>
    [HttpGet]
    [ProducesResponseType(typeof(UserProfile), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetProfile(CancellationToken cancellationToken)
    {
        var username = GetCurrentUsername();
        var staff = await queryProcessor.ProcessAsync(new GetStaffProfileQuery(username), cancellationToken);

        if (staff == null)
        {
            return NotFound(new ErrorResponse
            {
                Error = "Not Found",
                Detail = "Staff profile not found.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        return Ok(new UserProfile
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
            LastLoginIp = staff.LastLoginIp ?? "127.0.0.1",
            MustResetPassword = staff.MustResetPassword
        });
    }

    /// <summary>
    /// Update the current logged-in staff member's profile.
    /// </summary>
    /// <remarks>
    /// Updates specific profile fields (name, email, role, phone, department) of the current authenticated user.
    /// </remarks>
    /// <param name="request">The fields to update.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The updated profile details.</response>
    /// <response code="400">Invalid profile details provided.</response>
    /// <response code="401">Unauthorized / Missing or invalid token.</response>
    /// <response code="404">Profile not found.</response>
    [HttpPut]
    [ProducesResponseType(typeof(UserProfile), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateProfile([FromBody] ProfileUpdateRequest request, CancellationToken cancellationToken)
    {
        var username = GetCurrentUsername();
        var staff = await queryProcessor.ProcessAsync(new GetStaffProfileQuery(username), cancellationToken);

        if (staff == null)
        {
            return NotFound(new ErrorResponse
            {
                Error = "Not Found",
                Detail = "Staff profile not found.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        var staffId = new StaffId(staff.AggregateId);
        var updateCommand = new UpdateStaffProfileCommand(
            staffId,
            adminName: request.AdminName ?? staff.AdminName,
            adminEmail: request.AdminEmail ?? staff.AdminEmail,
            adminRole: request.AdminRole ?? staff.AdminRole,
            adminPhone: request.AdminPhone ?? staff.AdminPhone,
            adminDept: request.AdminDept ?? staff.AdminDept
        );

        await commandBus.PublishAsync(updateCommand, cancellationToken);

        // Fetch updated profile
        var updatedStaff = await queryProcessor.ProcessAsync(new GetStaffProfileQuery(username), cancellationToken);

        return Ok(new UserProfile
        {
            EmployeeId = updatedStaff!.EmployeeId,
            Username = updatedStaff.Username,
            AdminName = updatedStaff.AdminName,
            AdminEmail = updatedStaff.AdminEmail,
            AdminRole = updatedStaff.AdminRole,
            AdminPhone = updatedStaff.AdminPhone,
            AdminDept = updatedStaff.AdminDept,
            LastPasswordReset = updatedStaff.LastPasswordReset,
            TwoFactorEnabled = updatedStaff.TwoFactorEnabled,
            LastLogin = updatedStaff.LastLogin ?? DateTimeOffset.UtcNow,
            LastLoginIp = updatedStaff.LastLoginIp ?? "127.0.0.1",
            MustResetPassword = updatedStaff.MustResetPassword
        });
    }

    /// <summary>
    /// Get the list of classes assigned to the logged-in teacher.
    /// </summary>
    /// <remarks>
    /// Retrieves all active class assignments, schedule times, and student counts for the teacher.
    /// </remarks>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">A list of assigned classes.</response>
    /// <response code="401">Unauthorized / Missing or invalid token.</response>
    [HttpGet("classes")]
    [ProducesResponseType(typeof(List<AssignedClass>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetClasses(CancellationToken cancellationToken)
    {
        var employeeId = GetCurrentEmployeeId();
        var classes = await queryProcessor.ProcessAsync(new GetStaffClassesQuery(employeeId), cancellationToken);

        var response = classes.Select(c => new AssignedClass
        {
            ClassId = SchoolAdmissions.Core.Utilities.IdentityGuidParser.ParseGuid(c.ClassId),
            ClassName = c.ClassName,
            StudentCount = c.StudentCount,
            ScheduleTime = c.ScheduleTime,
            Room = c.Room,
            ScheduleDays = c.ScheduleDays
        }).ToList();

        return Ok(response);
    }

    /// <summary>
    /// Request a new class assignment.
    /// </summary>
    /// <remarks>
    /// Creates a request for a new class assignment (name, room, schedule, times) which is instantly approved for feedback purposes.
    /// </remarks>
    /// <param name="request">The class assignment request details.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="201">The class assignment was requested and processed.</response>
    /// <response code="401">Unauthorized / Missing or invalid token.</response>
    [HttpPost("classes/request")]
    [ProducesResponseType(typeof(RequestClassAssignmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RequestClass([FromBody] RequestClassAssignmentRequest request, CancellationToken cancellationToken)
    {
        var employeeId = GetCurrentEmployeeId();
        var classId = ClassAssignmentId.New;

        // Automatically assign the requested class to give instant feedback
        var assignCommand = new CreateClassAssignmentCommand(
            classId,
            employeeId: employeeId,
            className: request.ClassName,
            studentCount: 0, // start with 0 students
            scheduleTime: request.ScheduleTime,
            room: request.Room,
            scheduleDays: request.ScheduleDays
        );

        await commandBus.PublishAsync(assignCommand, cancellationToken);

        return Created("", new RequestClassAssignmentResponse
        {
            RequestId = SchoolAdmissions.Core.Utilities.IdentityGuidParser.ParseGuid(classId.Value),
            Status = "Pending"
        });
    }

    /// <summary>
    /// Retrieve the current user's notification preferences.
    /// </summary>
    /// <remarks>
    /// Gets preferences for email alerts, system messages, and weekly summaries.
    /// </remarks>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The user's notification settings.</response>
    /// <response code="401">Unauthorized / Missing or invalid token.</response>
    /// <response code="404">Profile not found.</response>
    [HttpGet("notifications")]
    [ProducesResponseType(typeof(NotificationSettings), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetNotificationSettings(CancellationToken cancellationToken)
    {
        var username = GetCurrentUsername();
        var staff = await queryProcessor.ProcessAsync(new GetStaffProfileQuery(username), cancellationToken);

        if (staff == null)
        {
            return NotFound(new ErrorResponse
            {
                Error = "Not Found",
                Detail = "Staff profile not found.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        return Ok(new NotificationSettings
        {
            EmailAlerts = staff.EmailAlerts,
            SystemMessages = staff.SystemMessages,
            WeeklySummary = staff.WeeklySummary
        });
    }

    /// <summary>
    /// Update the current user's notification preferences.
    /// </summary>
    /// <remarks>
    /// Updates preferences for email alerts, system messages, and weekly summaries.
    /// </remarks>
    /// <param name="request">The notification preferences to update.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The updated notification settings.</response>
    /// <response code="401">Unauthorized / Missing or invalid token.</response>
    /// <response code="404">Profile not found.</response>
    [HttpPut("notifications")]
    [ProducesResponseType(typeof(NotificationSettings), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateNotificationSettings([FromBody] NotificationSettings request, CancellationToken cancellationToken)
    {
        var username = GetCurrentUsername();
        var staff = await queryProcessor.ProcessAsync(new GetStaffProfileQuery(username), cancellationToken);

        if (staff == null)
        {
            return NotFound(new ErrorResponse
            {
                Error = "Not Found",
                Detail = "Staff profile not found.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        var staffId = new StaffId(staff.AggregateId);
        var updateCommand = new UpdateStaffNotificationsCommand(
            staffId,
            emailAlerts: request.EmailAlerts,
            systemMessages: request.SystemMessages,
            weeklySummary: request.WeeklySummary
        );

        await commandBus.PublishAsync(updateCommand, cancellationToken);

        return Ok(request);
    }
}
