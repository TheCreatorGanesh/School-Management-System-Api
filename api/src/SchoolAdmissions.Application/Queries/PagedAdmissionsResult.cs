using SchoolAdmissions.Application.ReadModels;

namespace SchoolAdmissions.Application.Queries;

public sealed record PagedAdmissionsResult(
    int TotalRecords,
    int PageNumber,
    int PageCount,
    IReadOnlyList<AdmissionReadModel> Items);
