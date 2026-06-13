namespace SchoolAdmissions.Core.DTOs.Admission;

public sealed record StartAdmissionResponse(
    string AdmissionId,
    string KidFullName,
    string Status,
    DateTimeOffset StartedAt
);