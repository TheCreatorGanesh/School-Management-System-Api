namespace SchoolAdmissions.Core.DTOs.Admission;

public sealed record StartReviewResponse(
    string AdmissionId,
    string Status,
    string OfficerId,
    string Message
);