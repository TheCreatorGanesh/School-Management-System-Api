using System.Security.Claims;
using EventFlow.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolAdmissions.Application.Queries;
using SchoolAdmissions.Core.DTOs;

namespace SchoolAdmissions.API.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/notifications")]
[Produces("application/json")]
public sealed class NotificationsController(
    IQueryProcessor queryProcessor,
    ILogger<NotificationsController> logger
) : ControllerBase
{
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
