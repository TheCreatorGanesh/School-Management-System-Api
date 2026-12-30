using EventFlow.Queries;
using SchoolAdmissions.Core.DTOs;

namespace SchoolAdmissions.Application.Queries;

/// <summary>
/// Query for retrieving a paginated, filterable, and searchable list of teachers for the registry.
/// </summary>
public sealed class GetTeachersQuery(int page, int limit, string? status, string? department, string? search)
    : IQuery<TeacherRegistryResponse>
{
    public int Page { get; } = page;
    public int Limit { get; } = limit;
    public string? Status { get; } = status;
    public string? Department { get; } = department;
    public string? Search { get; } = search;
}
