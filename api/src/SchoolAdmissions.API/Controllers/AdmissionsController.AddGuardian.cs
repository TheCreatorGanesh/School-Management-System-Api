using Microsoft.AspNetCore.Mvc;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Core.DTOs.Admission;
using SchoolAdmissions.Core.Exceptions;
using SchoolAdmissions.Core.ValueObjects;

namespace SchoolAdmissions.API.Controllers;

public sealed partial class AdmissionsController
{
    
    // ── POST /api/admissions/{id}/guardian ────────────────────────────────────

    /// <summary>Adds a guardian contact to an existing application.</summary>
    [HttpPost("{id}/guardian")]
    [ProducesResponseType(typeof(AddGuardianResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [Produces("application/json")]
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

            return Ok(
                new AddGuardianResponse
                {
                    AdmissionId = id,
                    GuardianFullName = request.FullName,
                    IsPrimary = request.IsPrimary,
                    Message = $"Guardian '{request.FullName}' added successfully."
                });
        }
        catch (DomainException ex)
        {
            return BadRequest(DomainError(ex));
        }
    }

}