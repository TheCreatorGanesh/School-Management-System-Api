using EventFlow.PostgreSql.Connections;
using EventFlow.Queries;
using SchoolAdmissions.Application.ReadModels;
using SchoolAdmissions.Core.DTOs;

namespace SchoolAdmissions.Application.Queries;

public sealed class GetStaffProfileQueryHandler
    : IQueryHandler<GetStaffProfileQuery, StaffReadModel?>
{
    private readonly IPostgreSqlConnection _connection;

    public GetStaffProfileQueryHandler(IPostgreSqlConnection connection) =>
        _connection = connection;

    public async Task<StaffReadModel?> ExecuteQueryAsync(
        GetStaffProfileQuery query,
        CancellationToken cancellationToken)
    {
        var val = query.UsernameOrId.ToLowerInvariant();
        var prefix = val.Contains('@') ? val.Split('@')[0] : val;
        var rows = await _connection.QueryAsync<StaffReadModel>(
            default,
            cancellationToken,
            "SELECT * FROM staff WHERE LOWER(username) = @Val OR LOWER(employeeid) = @Val OR LOWER(adminemail) = @Val OR LOWER(username) = @Prefix LIMIT 1",
            new { Val = val, Prefix = prefix });

        return rows.FirstOrDefault();
    }
}

public sealed class GetStaffClassesQueryHandler
    : IQueryHandler<GetStaffClassesQuery, IReadOnlyList<ClassReadModel>>
{
    private readonly IPostgreSqlConnection _connection;

    public GetStaffClassesQueryHandler(IPostgreSqlConnection connection) =>
        _connection = connection;

    public async Task<IReadOnlyList<ClassReadModel>> ExecuteQueryAsync(
        GetStaffClassesQuery query,
        CancellationToken cancellationToken)
    {
        var rows = await _connection.QueryAsync<ClassReadModel>(
            default,
            cancellationToken,
            "SELECT * FROM class WHERE employeeid = @EmployeeId ORDER BY classname ASC",
            new { EmployeeId = query.EmployeeId });

        return rows.ToList();
    }
}

public sealed class GetStaffNotificationsQueryHandler
    : IQueryHandler<GetStaffNotificationsQuery, IReadOnlyList<NotificationReadModel>>
{
    private readonly IPostgreSqlConnection _connection;

    public GetStaffNotificationsQueryHandler(IPostgreSqlConnection connection) =>
        _connection = connection;

    public async Task<IReadOnlyList<NotificationReadModel>> ExecuteQueryAsync(
        GetStaffNotificationsQuery query,
        CancellationToken cancellationToken)
    {
        var rows = await _connection.QueryAsync<NotificationReadModel>(
            default,
            cancellationToken,
            "SELECT * FROM notification WHERE employeeid = @EmployeeId ORDER BY createdat DESC",
            new { EmployeeId = query.EmployeeId });

        return rows.ToList();
    }
}

public sealed class SearchDashboardQueryHandler
    : IQueryHandler<SearchDashboardQuery, DashboardSearchResult>
{
    private readonly IPostgreSqlConnection _connection;

    public SearchDashboardQueryHandler(IPostgreSqlConnection connection) =>
        _connection = connection;

    public async Task<DashboardSearchResult> ExecuteQueryAsync(
        SearchDashboardQuery query,
        CancellationToken cancellationToken)
    {
        var searchTerm = $"%{query.QueryText.Trim().ToLowerInvariant()}%";
        var param = new { SearchTerm = searchTerm };

        // 1. Search students (from approved/submitted/any admissions depending on matching)
        // Selecting admissionid as studentid, kidfullname as studentname, and grade as grade
        var studentRows = await _connection.QueryAsync<AdmissionReadModel>(
            default,
            cancellationToken,
            "SELECT * FROM admission WHERE LOWER(kidfullname) LIKE @SearchTerm OR LOWER(grade) LIKE @SearchTerm",
            param);

        var studentsList = studentRows.Select(s =>
        {
            var guid = SchoolAdmissions.Core.Utilities.IdentityGuidParser.ParseGuid(s.AdmissionId);
            var hash = Math.Abs(guid.GetHashCode()) % 9000 + 1000;
            var year = s.StartedAt.Year;
            return new SearchStudentItem
            {
                StudentId = $"STU-{year}-{hash}",
                StudentName = s.KidFullName,
                Grade = s.Grade
            };
        }).ToList();

        // 2. Search teachers (from staff)
        var teacherRows = await _connection.QueryAsync<StaffReadModel>(
            default,
            cancellationToken,
            "SELECT * FROM staff WHERE LOWER(adminname) LIKE @SearchTerm OR LOWER(admindept) LIKE @SearchTerm OR LOWER(adminrole) LIKE @SearchTerm",
            param);

        var teachersList = teacherRows.Select(t => new SearchTeacherItem
        {
            EmployeeId = t.EmployeeId,
            TeacherName = t.AdminName,
            Department = t.AdminDept
        }).ToList();

        // 3. Search classes
        var classRows = await _connection.QueryAsync<ClassReadModel>(
            default,
            cancellationToken,
            "SELECT * FROM class WHERE LOWER(classname) LIKE @SearchTerm OR LOWER(room) LIKE @SearchTerm OR LOWER(scheduledays) LIKE @SearchTerm",
            param);

        var classesList = classRows.Select(c => new AssignedClass
        {
            ClassId = Guid.Parse(c.ClassId),
            ClassName = c.ClassName,
            StudentCount = c.StudentCount,
            ScheduleTime = c.ScheduleTime,
            Room = c.Room,
            ScheduleDays = c.ScheduleDays
        }).ToList();

        return new DashboardSearchResult
        {
            Students = studentsList,
            Teachers = teachersList,
            Classes = classesList
        };
    }
}
