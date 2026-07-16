using System.Threading;
using System.Threading.Tasks;
using EventFlow.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SchoolAdmissions.Application.Queries;
using SchoolAdmissions.Core.DTOs;

namespace SchoolAdmissions.API.Controllers;

/// <summary>
/// Controller for managing and querying the student registry.
/// </summary>
[Authorize]
[ApiController]
[Route("api/v1/students")]
[Produces("application/json")]
public sealed class StudentsController(
    IQueryProcessor queryProcessor,
    ILogger<StudentsController> logger
) : ControllerBase
{
    /// <summary>
    /// Retrieve list of students for the registry.
    /// </summary>
    /// <remarks>
    /// Returns a paginated, filterable, and searchable list of students.
    /// </remarks>
    /// <param name="page">Page number for pagination (default: 1).</param>
    /// <param name="limit">Number of records per page (default: 8).</param>
    /// <param name="status">Filter students by enrollment status (Active, Pending, On Leave, Graduated).</param>
    /// <param name="search">Search term to filter by student name or student ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">A list of students and pagination metadata.</response>
    /// <response code="401">Unauthorized / Missing or invalid token.</response>
    [HttpGet]
    [ProducesResponseType(typeof(StudentRegistryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetStudents(
        [FromQuery] int page = 1,
        [FromQuery] int limit = 8,
        [FromQuery] string? status = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Fetching student registry. Page: {Page}, Limit: {Limit}, Status: {Status}, Search: {Search}",
            page, limit, status, search);

        var query = new GetStudentsQuery(page, limit, status, search);
        var result = await queryProcessor.ProcessAsync(query, cancellationToken);

        return Ok(result);
    }
}
