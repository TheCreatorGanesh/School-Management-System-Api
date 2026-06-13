using Microsoft.AspNetCore.Mvc;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Core.DTOs.Admission;
using SchoolAdmissions.Core.Exceptions;
using SchoolAdmissions.Core.ValueObjects;

namespace SchoolAdmissions.API.Controllers;

public partial class AdmissionsController
{
    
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

            return Ok(new StartReviewResponse
            {
                AdmissionId = id,
                Status = ApplicationStatus.UnderReview.ToString(),
                OfficerId = request.OfficerId,
                Message = "Application is now under active review."
            });
        }
        catch (DomainException ex)
        {
            return BadRequest(DomainError(ex));
        }
    }

}