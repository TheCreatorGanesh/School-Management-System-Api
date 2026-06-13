namespace SchoolAdmissions.Core.DTOs.Admission;

public sealed record DecisionResponse(
    string AdmissionId,
    string Status,
    string OfficerId,
    string? Remarks,
    DateTimeOffset DecidedAt,
    string Message
);