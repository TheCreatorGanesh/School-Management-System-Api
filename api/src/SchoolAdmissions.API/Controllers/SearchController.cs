using System.Security.Claims;
using EventFlow.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolAdmissions.Application.Queries;
using SchoolAdmissions.Core.DTOs;

namespace SchoolAdmissions.API.Controllers;

[Authorize]
[ApiController]
[Route("api/v1/search")]
[Produces("application/json")]
public sealed class SearchController(
    IQueryProcessor queryProcessor,
    ILogger<SearchController> logger
) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(DashboardSearchResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Search([FromQuery] string q, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(q))
        {
            return BadRequest(new ErrorResponse
            {
                Error = "Bad Request",
                Detail = "Search term query string 'q' is required and cannot be empty.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        logger.LogInformation("Dashboard search triggered by {EmployeeId} with query: {Query}", employeeId, q);

        var result = await queryProcessor.ProcessAsync(new SearchDashboardQuery(q, employeeId), cancellationToken);

        return Ok(result);
    }
}
