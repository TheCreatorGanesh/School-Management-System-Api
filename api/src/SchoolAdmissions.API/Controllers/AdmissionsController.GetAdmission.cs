using EventFlow.Queries;
using Microsoft.AspNetCore.Mvc;
using SchoolAdmissions.Application.ReadModels;

namespace SchoolAdmissions.API.Controllers;

public sealed partial class AdmissionsController
{
    
    // ── GET /api/admissions/{id} ──────────────────────────────────────────────

    /// <summary>Retrieves the details of a specific admission application.</summary>
    /// <param name="id">The admission ID to retrieve.</param>
    /// <param name="cancellationToken">A cancellation token to stop the operation.</param>
    /// <returns>
    /// 200 OK with the <see cref="AdmissionReadModel"/> object if found;
    /// 404 Not Found if the admission ID is invalid or does not exist.
    /// </returns>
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

}