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

    /// <summary>
    /// Retrieve detailed information for a specific student.
    /// </summary>
    /// <remarks>
    /// Returns comprehensive student details including personal information, academic standing, parental contact, and enrollment history.
    /// </remarks>
    /// <param name="studentId">Unique student identification code (e.g., STU-2024-0412)</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <response code="200">Detailed student information retrieved successfully.</response>
    /// <response code="400">Invalid student ID format.</response>
    /// <response code="401">Unauthorized / Missing or invalid token.</response>
    /// <response code="404">Student not found.</response>
    [HttpGet("{studentId}")]
    [ProducesResponseType(typeof(StudentDetails), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStudentDetails(
        string studentId,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Fetching details for student ID: {StudentId}", studentId);

        if (string.IsNullOrWhiteSpace(studentId) || !System.Text.RegularExpressions.Regex.IsMatch(studentId, "^STU-\\d{4}-\\d{4}$", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
        {
            return BadRequest(new ErrorResponse
            {
                Error = "Bad Request",
                Detail = "Invalid student ID format. Expected format is STU-YYYY-XXXX (e.g. STU-2024-0412).",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        var query = new GetStudentDetailsQuery(studentId);
        var result = await queryProcessor.ProcessAsync(query, cancellationToken);

        if (result == null)
        {
            return NotFound(new ErrorResponse
            {
                Error = "Not Found",
                Detail = $"Student with ID '{studentId}' not found.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        return Ok(result);
    }
}
