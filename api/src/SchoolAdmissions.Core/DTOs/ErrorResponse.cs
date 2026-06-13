namespace SchoolAdmissions.Core.DTOs;

public sealed record ErrorResponse(
    string Error,
    string Detail,
    string TraceId
);