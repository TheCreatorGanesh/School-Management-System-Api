using System.Security.Claims;
using EventFlow.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolAdmissions.Application.Queries;
using SchoolAdmissions.Core.DTOs;

namespace SchoolAdmissions.API.Controllers;

/// <summary>
/// Controller for retrieving user alerts and system notifications.
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/notifications")]
[Produces("application/json")]
public sealed class NotificationsController(
    IQueryProcessor queryProcessor,
    ILogger<NotificationsController> logger
) : ControllerBase
{
    /// <summary>
    /// Retrieve system notifications and alerts for the logged-in staff member.
    /// </summary>
    /// <remarks>
    /// Returns a list of all active or archived notifications for the current authenticated user.
    /// </remarks>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">A list of notifications and alerts.</response>
    /// <response code="401">Unauthorized / Missing or invalid token.</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<NotificationItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetNotifications(CancellationToken cancellationToken)
    {
        var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new InvalidOperationException("Employee ID claim not found.");
        logger.LogInformation("Fetching notifications for employee: {EmployeeId}", employeeId);

        var notifications = await queryProcessor.ProcessAsync(new GetStaffNotificationsQuery(employeeId), cancellationToken);

        var response = notifications.Select(n => new NotificationItem
        {
            Id = SchoolAdmissions.Core.Utilities.IdentityGuidParser.ParseGuid(n.NotificationId),
            Title = n.Title,
            Message = n.Message,
            Type = n.Type,
            CreatedAt = n.CreatedAt,
            Read = n.Read
        }).ToList();

        return Ok(response);
    }
}
