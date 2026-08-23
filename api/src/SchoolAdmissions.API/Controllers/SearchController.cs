using System.Security.Claims;
using EventFlow.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolAdmissions.Application.Queries;
using SchoolAdmissions.Core.DTOs;

namespace SchoolAdmissions.API.Controllers;

/// <summary>
/// Controller for dashboard search operations across students, teachers, and classes.
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/search")]
[Produces("application/json")]
public sealed class SearchController(
    IQueryProcessor queryProcessor,
    ILogger<SearchController> logger
) : ControllerBase
{
    /// <summary>
    /// Execute a global search query.
    /// </summary>
    /// <remarks>
    /// Searches for students, teachers, and classes matching the search term 'q'.
    /// </remarks>
    /// <param name="q">The search query keyword (non-empty).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">The search results containing students, teachers, and classes.</response>
    /// <response code="400">Search query parameter 'q' is missing or empty.</response>
    /// <response code="401">Unauthorized / Missing or invalid token.</response>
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
