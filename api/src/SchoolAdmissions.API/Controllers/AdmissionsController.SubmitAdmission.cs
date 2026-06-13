using Microsoft.AspNetCore.Mvc;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Core.DTOs.Admission;
using SchoolAdmissions.Core.Exceptions;
using SchoolAdmissions.Core.ValueObjects;

namespace SchoolAdmissions.API.Controllers;

public sealed partial class AdmissionsController
{
   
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

            return Ok(new SubmitAdmissionResponse
                {
                AdmissionId = id,
                Status = ApplicationStatus.Submitted.ToString(),
                SubmittedAt = DateTimeOffset.UtcNow,
                Message = "Application submitted. Awaiting admissions officer review."
                });
        }
        catch (DomainException ex)
        {
            return BadRequest(DomainError(ex));
        }
    }
 
}