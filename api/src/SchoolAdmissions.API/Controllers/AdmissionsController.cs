using EventFlow;
using EventFlow.Queries;
using Microsoft.AspNetCore.Mvc;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Core.Exceptions;
using SchoolAdmissions.Core.Identities;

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
/// happens inside the <see cref="Core.Aggregates.AdmissionAggregate"/>.
/// </summary>
[ApiController]
[Route("api/admissions")]
[Produces("application/json")]
public sealed partial class AdmissionsController(
    ICommandBus commandBus,
    IQueryProcessor queryProcessor,
    ILogger<AdmissionsController> logger
) : ControllerBase
{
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

    private ErrorResponse DomainError(DomainException ex) => new ErrorResponse()
        {
            Error = "Domain Invariant Violation",
            Detail = ex.Message,
            TraceId = HttpContext.TraceIdentifier
        };

    private ErrorResponse NotFoundError(string id) =>new ErrorResponse()
    {
        Error = "Not Found",
        Detail = $"No admission application found with ID '{id}'.",
        TraceId = HttpContext.TraceIdentifier
    };
}
