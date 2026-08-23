using EventFlow.Queries;

namespace SchoolAdmissions.Application.Queries;

public sealed class GetAllAdmissionsQuery(int pageNumber, int pageCount)
    : IQuery<PagedAdmissionsResult>
{
    public int PageNumber { get; } = pageNumber;
    public int PageCount { get; } = pageCount;
}
