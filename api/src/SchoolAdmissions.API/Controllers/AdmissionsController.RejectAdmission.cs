using Microsoft.AspNetCore.Mvc;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Core.DTOs.Admission;
using SchoolAdmissions.Core.Exceptions;
using SchoolAdmissions.Core.ValueObjects;

namespace SchoolAdmissions.API.Controllers;

public sealed partial class AdmissionsController
{
    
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

            return Ok(new DecisionResponse
            {
                AdmissionId = id,
                Status = ApplicationStatus.Rejected.ToString(),
                OfficerId = request.OfficerId,
                DecidedAt = DateTimeOffset.UtcNow,
                Message = "Application REJECTED. The applicant will be notified with the decision."
            });
        }
        catch (DomainException ex)
        {
            return BadRequest(DomainError(ex));
        }
    }

}