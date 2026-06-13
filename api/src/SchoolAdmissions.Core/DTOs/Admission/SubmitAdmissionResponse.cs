namespace SchoolAdmissions.Core.DTOs.Admission;

public sealed record SubmitAdmissionResponse(
    string AdmissionId,
    string Status,
    DateTimeOffset SubmittedAt,
    string Message
);