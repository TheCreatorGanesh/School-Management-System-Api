using EventFlow.Queries;
using SchoolAdmissions.Core.DTOs;

namespace SchoolAdmissions.Application.Queries;

/// <summary>
/// Query for retrieving a paginated, filterable, and searchable list of students for the registry.
/// </summary>
public sealed class GetStudentsQuery(int page, int limit, string? status, string? search)
    : IQuery<StudentRegistryResponse>
{
    public int Page { get; } = page;
    public int Limit { get; } = limit;
    public string? Status { get; } = status;
    public string? Search { get; } = search;
}
