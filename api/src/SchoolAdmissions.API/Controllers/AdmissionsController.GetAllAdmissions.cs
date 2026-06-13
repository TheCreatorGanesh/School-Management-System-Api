using Microsoft.AspNetCore.Mvc;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Application.Queries;

#pragma warning disable CS1573 // Parameter has no matching param tag in the XML comment (but other parameters do)

namespace SchoolAdmissions.API.Controllers;

public sealed partial class AdmissionsController
{
    private const int DefaultPageNumber = 1;
    private const int DefaultPageCount = 20;
    private const int MaxPageCount = 100;

    // ── GET /api/admissions ───────────────────────────────────────────────────

    /// <summary>
    /// Returns a paginated list of admission applications from the PostgreSQL read model.
    /// </summary>
    /// <param name="pageNumber">1-based page index (default 1).</param>
    /// <param name="pageCount">Number of records per page (default 20, max 100).</param>
    [HttpGet(Name = nameof(GetAllAdmissions))]
    [ProducesResponseType(typeof(PagedAdmissionsResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAllAdmissions(
        [FromQuery] int pageNumber = DefaultPageNumber,
        [FromQuery] int pageCount = DefaultPageCount,
        CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1)
        {
            return BadRequest(new ErrorResponse
            {
                Error = "Invalid Request",
                Detail = "pageNumber must be greater than or equal to 1.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        if (pageCount < 1 || pageCount > MaxPageCount)
        {
            return BadRequest(new ErrorResponse
            {
                Error = "Invalid Request",
                Detail = $"pageCount must be between 1 and {MaxPageCount}.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        var result = await queryProcessor.ProcessAsync(
            new GetAllAdmissionsQuery(pageNumber, pageCount),
            cancellationToken);

        return Ok(result);
    }
}
