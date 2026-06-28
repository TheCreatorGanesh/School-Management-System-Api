using EventFlow.Queries;
using SchoolAdmissions.Application.ReadModels;
using SchoolAdmissions.Core.DTOs;

namespace SchoolAdmissions.Application.Queries;

public sealed class GetStaffProfileQuery(string usernameOrId) : IQuery<StaffReadModel?>
{
    public string UsernameOrId { get; } = usernameOrId;
}

public sealed class GetStaffClassesQuery(string employeeId) : IQuery<IReadOnlyList<ClassReadModel>>
{
    public string EmployeeId { get; } = employeeId;
}

public sealed class GetStaffNotificationsQuery(string employeeId) : IQuery<IReadOnlyList<NotificationReadModel>>
{
    public string EmployeeId { get; } = employeeId;
}

public sealed class SearchDashboardQuery(string queryText, string currentEmployeeId) : IQuery<DashboardSearchResult>
{
    public string QueryText { get; } = queryText;
    public string CurrentEmployeeId { get; } = currentEmployeeId;
}
