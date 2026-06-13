using Microsoft.AspNetCore.Mvc;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Core.DTOs.Admission;
using SchoolAdmissions.Core.Exceptions;
using SchoolAdmissions.Core.ValueObjects;

namespace SchoolAdmissions.API.Controllers;

public sealed partial class AdmissionsController
{
    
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

            return Ok(new DecisionResponse
            {
                AdmissionId = id,
                Status = ApplicationStatus.Approved.ToString(),
                OfficerId = request.OfficerId,
                Remarks = request.Remarks,
                DecidedAt = DateTimeOffset.UtcNow,
                Message = "Application APPROVED. The student's admission is confirmed."
            });
        }
        catch (DomainException ex)
        {
            return BadRequest(DomainError(ex));
        }
    }

}