using Microsoft.AspNetCore.Mvc;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Core.DTOs.Admission;
using SchoolAdmissions.Core.Exceptions;
using SchoolAdmissions.Core.Identities;
using SchoolAdmissions.Core.ValueObjects;

namespace SchoolAdmissions.API.Controllers;

public sealed partial class AdmissionsController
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
                "Admission application started: {AdmissionId} for kid: {KidFullName} with DateOfBirth: {KidDateOfBirth} for Grade: {Grade}",
                admissionId.Value, request.KidFullName, request.DateOfBirth, request.Grade);

            return CreatedAtAction(
                nameof(GetAdmission),
                new { id = admissionId.Value },
                new StartAdmissionResponse
                {
                    AdmissionId = admissionId.Value,
                    KidFullName = request.KidFullName,
                    Status = ApplicationStatus.Draft.ToString(),
                    StartedAt = DateTimeOffset.UtcNow
                });
        }
        catch (DomainException ex)
        {
            logger.LogError(
                "Admission application failed for kid: {KidFullName} with DateOfBirth: {KidDateOfBirth} for Grade: {Grade}. Error: {Error}",
                request.KidFullName, request.DateOfBirth, request.Grade, ex.Message);
            return BadRequest(DomainError(ex));
        }
    }

}