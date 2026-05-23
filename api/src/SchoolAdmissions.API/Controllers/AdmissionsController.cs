using EventFlow;
using EventFlow.Queries;
using Microsoft.AspNetCore.Mvc;
using SchoolAdmissions.API.DTOs;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Application.ReadModels;
using SchoolAdmissions.Domain.Exceptions;
using SchoolAdmissions.Domain.Identities;
using SchoolAdmissions.Domain.ValueObjects;

namespace SchoolAdmissions.API.Controllers;

/// <summary>
/// HTTP API surface for the School Admissions bounded context.
///
/// Responsibility boundary:
///   • Deserialize HTTP requests into Commands.
///   • Dispatch Commands through EventFlow's <see cref="ICommandBus"/>.
///   • Translate domain exceptions into appropriate HTTP status codes.
///   • Return clean, versioned response DTOs.
///
/// This controller contains ZERO business logic. All invariant enforcement
/// happens inside the <see cref="Domain.Aggregates.AdmissionAggregate"/>.
/// </summary>
[ApiController]
[Route("api/admissions")]
[Produces("application/json")]
public sealed class AdmissionsController(
    ICommandBus commandBus,
    IQueryProcessor queryProcessor,
    ILogger<AdmissionsController> logger
) : ControllerBase
{
    // ── POST /api/admissions/start ────────────────────────────────────────────

    /// <summary>Starts a new admission application for a child.</summary>
    [HttpPost("start")]
    [ProducesResponseType(typeof(StartAdmissionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> StartAdmission(
        [FromBody] StartAdmissionRequest request,
        CancellationToken cancellationToken)
    {
        var admissionId = AdmissionId.New;

        try
        {
            var kidDetails = KidDetails.Create(
                request.KidFullName,
                request.DateOfBirth,
                request.Grade);

            var command = new StartAdmissionCommand(admissionId, kidDetails, request.AcademicYear);
            await commandBus.PublishAsync(command, cancellationToken);

            logger.LogInformation(
                "Admission application started: {AdmissionId} for kid: {KidFullName}",
                admissionId.Value, request.KidFullName);

            return CreatedAtAction(
                nameof(GetAdmission),
                new { id = admissionId.Value },
                new StartAdmissionResponse(
                    admissionId.Value,
                    request.KidFullName,
                    ApplicationStatus.Draft.ToString(),
                    DateTimeOffset.UtcNow));
        }
        catch (DomainException ex)
        {
            return BadRequest(DomainError(ex));
        }
    }

    // ── POST /api/admissions/{id}/guardian ────────────────────────────────────

    /// <summary>Adds a guardian contact to an existing application.</summary>
    [HttpPost("{id}/guardian")]
    [ProducesResponseType(typeof(AddGuardianResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddGuardian(
        [FromRoute] string id,
        [FromBody] AddGuardianRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryParseAdmissionId(id, out var admissionId))
            return NotFound(NotFoundError(id));

        try
        {
            var guardian = GuardianContact.Create(
                request.FullName,
                request.Relationship,
                request.PhoneNumber,
                request.Email,
                request.IsPrimary);

            var command = new AddGuardianCommand(admissionId!, guardian);
            await commandBus.PublishAsync(command, cancellationToken);

            return Ok(new AddGuardianResponse(
                id, request.FullName, request.IsPrimary,
                $"Guardian '{request.FullName}' added successfully."));
        }
        catch (DomainException ex)
        {
            return BadRequest(DomainError(ex));
        }
    }

    // ── POST /api/admissions/{id}/submit ─────────────────────────────────────

    /// <summary>Formally submits an application for school review.</summary>
    [HttpPost("{id}/submit")]
    [ProducesResponseType(typeof(SubmitAdmissionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SubmitAdmission(
        [FromRoute] string id,
        CancellationToken cancellationToken)
    {
        if (!TryParseAdmissionId(id, out var admissionId))
            return NotFound(NotFoundError(id));

        try
        {
            await commandBus.PublishAsync(new SubmitAdmissionCommand(admissionId!), cancellationToken);

            return Ok(new SubmitAdmissionResponse(
                id,
                ApplicationStatus.Submitted.ToString(),
                DateTimeOffset.UtcNow,
                "Application submitted. Awaiting admissions officer review."));
        }
        catch (DomainException ex)
        {
            return BadRequest(DomainError(ex));
        }
    }

    // ── POST /api/admissions/{id}/review ─────────────────────────────────────

    /// <summary>Moves the application into active review by an admissions officer.</summary>
    [HttpPost("{id}/review")]
    [ProducesResponseType(typeof(StartReviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> StartReview(
        [FromRoute] string id,
        [FromBody] StartReviewRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryParseAdmissionId(id, out var admissionId))
            return NotFound(NotFoundError(id));

        try
        {
            await commandBus.PublishAsync(
                new StartReviewCommand(admissionId!, request.OfficerId), cancellationToken);

            return Ok(new StartReviewResponse(
                id, ApplicationStatus.UnderReview.ToString(),
                request.OfficerId,
                "Application is now under active review."));
        }
        catch (DomainException ex)
        {
            return BadRequest(DomainError(ex));
        }
    }

    // ── POST /api/admissions/{id}/approve ────────────────────────────────────

    /// <summary>Approves the admission application. Terminal action.</summary>
    [HttpPost("{id}/approve")]
    [ProducesResponseType(typeof(DecisionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ApproveAdmission(
        [FromRoute] string id,
        [FromBody] ApproveAdmissionRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryParseAdmissionId(id, out var admissionId))
            return NotFound(NotFoundError(id));

        try
        {
            await commandBus.PublishAsync(
                new ApproveAdmissionCommand(admissionId!, request.OfficerId, request.Remarks),
                cancellationToken);

            return Ok(new DecisionResponse(
                id, ApplicationStatus.Approved.ToString(),
                request.OfficerId, request.Remarks, DateTimeOffset.UtcNow,
                "Application APPROVED. The student's admission is confirmed."));
        }
        catch (DomainException ex)
        {
            return BadRequest(DomainError(ex));
        }
    }

    // ── POST /api/admissions/{id}/reject ─────────────────────────────────────

    /// <summary>Rejects the admission application. Terminal action.</summary>
    [HttpPost("{id}/reject")]
    [ProducesResponseType(typeof(DecisionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RejectAdmission(
        [FromRoute] string id,
        [FromBody] RejectAdmissionRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryParseAdmissionId(id, out var admissionId))
            return NotFound(NotFoundError(id));

        try
        {
            await commandBus.PublishAsync(
                new RejectAdmissionCommand(admissionId!, request.OfficerId, request.RejectionReason),
                cancellationToken);

            return Ok(new DecisionResponse(
                id, ApplicationStatus.Rejected.ToString(),
                request.OfficerId, request.RejectionReason, DateTimeOffset.UtcNow,
                "Application REJECTED. The applicant will be notified with the decision."));
        }
        catch (DomainException ex)
        {
            return BadRequest(DomainError(ex));
        }
    }

    // ── GET /api/admissions/{id} ──────────────────────────────────────────────

    /// <summary>Retrieves the current read-model snapshot for an admission application.</summary>
    [HttpGet("{id}", Name = nameof(GetAdmission))]
    [ProducesResponseType(typeof(AdmissionReadModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAdmission(
        [FromRoute] string id,
        CancellationToken cancellationToken)
    {
        if (!TryParseAdmissionId(id, out var admissionId))
            return NotFound(NotFoundError(id));

        // ReadModelByIdQuery fetches directly by aggregate ID — no predicate scan needed.
        // Works correctly with both InMemoryReadStore and persistent read model stores.
        logger.LogWarning("[CTRL_DIAG] queryProcessor hash={Hash} ({Type})",
            queryProcessor.GetHashCode(), queryProcessor.GetType().Name);

        var query = new ReadModelByIdQuery<AdmissionReadModel>(admissionId!.Value);
        var readModel = await queryProcessor.ProcessAsync(query, cancellationToken);

        logger.LogWarning("[CTRL_DIAG] readModel={ReadModel}",
            readModel != null ? System.Text.Json.JsonSerializer.Serialize(readModel) : "NULL");

        if (readModel is null)
            return NotFound(NotFoundError(id));

        return Ok(readModel);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Private helpers
    // ─────────────────────────────────────────────────────────────────────────

    private static bool TryParseAdmissionId(string id, out AdmissionId? admissionId)
    {
        try
        {
            admissionId = AdmissionId.With(id);
            return true;
        }
        catch
        {
            admissionId = null;
            return false;
        }
    }

    private ErrorResponse DomainError(DomainException ex) =>
        new("Domain Invariant Violation", ex.Message, HttpContext.TraceIdentifier);

    private ErrorResponse NotFoundError(string id) =>
        new("Not Found",
            $"No admission application found with ID '{id}'.",
            HttpContext.TraceIdentifier);
}
