using EventFlow.Core;
using EventFlow.PostgreSql.Connections;
using FluentAssertions;
using NSubstitute;
using SchoolAdmissions.Application.Queries;
using SchoolAdmissions.Application.ReadModels;

namespace SchoolAdmissions.UnitTests.Queries;

public sealed class QueryHandlerTests
{
    private static IPostgreSqlConnection CreateMockConnection() =>
        Substitute.For<IPostgreSqlConnection>();

    [Fact]
    public async Task GetAllAdmissionsQueryHandler_ReturnsPagedResult()
    {
        var conn = CreateMockConnection();
        conn.QueryAsync<int>(Arg.Any<Label>(), Arg.Any<CancellationToken>(), Arg.Any<string>(), Arg.Any<object?>())
            .Returns(Task.FromResult<IReadOnlyCollection<int>>([2]));
        conn.QueryAsync<AdmissionReadModel>(Arg.Any<Label>(), Arg.Any<CancellationToken>(), Arg.Any<string>(), Arg.Any<object?>())
            .Returns(Task.FromResult<IReadOnlyCollection<AdmissionReadModel>>([
                new AdmissionReadModel { AdmissionId = Guid.NewGuid().ToString(), KidFullName = "Kid 1" }
            ]));

        var handler = new GetAllAdmissionsQueryHandler(conn);
        var result = await handler.ExecuteQueryAsync(new GetAllAdmissionsQuery(1, 10), CancellationToken.None);

        result.TotalRecords.Should().Be(2);
        result.PageNumber.Should().Be(1);
        result.PageCount.Should().Be(10);
        result.Items.Should().HaveCount(1);
    }

    [Theory]
    [InlineData(0, 0, "On Leave", "Mathematics", "alice")]
    [InlineData(1, 5, "Active", "Science", null)]
    [InlineData(2, 10, null, "Humanities", "")]
    [InlineData(1, 8, "Leave", "Physics", "dr")]
    public async Task GetTeachersQueryHandler_HandlesFiltersAndQualifications(
        int page, int limit, string? status, string? dept, string? search)
    {
        var conn = CreateMockConnection();
        conn.QueryAsync<int>(Arg.Any<Label>(), Arg.Any<CancellationToken>(), Arg.Any<string>(), Arg.Any<object?>())
            .Returns(Task.FromResult<IReadOnlyCollection<int>>([3]));
        conn.QueryAsync<StaffReadModel>(Arg.Any<Label>(), Arg.Any<CancellationToken>(), Arg.Any<string>(), Arg.Any<object?>())
            .Returns(Task.FromResult<IReadOnlyCollection<StaffReadModel>>([
                new StaffReadModel
                {
                    EmployeeId = "EMP-1",
                    Name = "Dr. Alice",
                    Role = "Senior Mathematics Teacher",
                    Dept = "Mathematics Office",
                    Status = "Leave",
                    ProfessionalBio = "Ph.D in Math"
                },
                new StaffReadModel
                {
                    EmployeeId = "EMP-2",
                    Name = "Bob",
                    Role = "Lead English Teacher",
                    Dept = "Humanities",
                    Status = "Active",
                    ProfessionalBio = "M.A. Literature"
                },
                new StaffReadModel
                {
                    EmployeeId = "EMP-3",
                    Name = "Carl",
                    Role = "Physical Education Coach",
                    Dept = "Sports",
                    Status = "Active"
                }
            ]));

        var handler = new GetTeachersQueryHandler(conn);
        var result = await handler.ExecuteQueryAsync(
            new GetTeachersQuery(page, limit, status, dept, search), CancellationToken.None);

        result.TotalTeachers.Should().Be(3);
        result.Teachers.Should().HaveCount(3);
        result.Teachers[0].Status.Should().Be("On Leave");
        result.Teachers[0].Department.Should().Be("Mathematics");
        result.Teachers[0].Qualification.Should().Be("Ph.D. Mathematics");
        result.Teachers[1].Qualification.Should().Be("M.A. English Lit");
        result.Teachers[2].Qualification.Should().Be("B.Ed. Physical Ed");
    }

    [Theory]
    [InlineData(0, 0, null, "emma")]
    [InlineData(1, 5, "Active", null)]
    [InlineData(1, 5, "Pending", "")]
    [InlineData(1, 5, "On Leave", null)]
    [InlineData(1, 5, "Graduated", null)]
    [InlineData(1, 5, "Rejected", null)]
    public async Task GetStudentsQueryHandler_MapsStatusesAndPagination(
        int page, int limit, string? status, string? search)
    {
        var conn = CreateMockConnection();
        conn.QueryAsync<int>(Arg.Any<Label>(), Arg.Any<CancellationToken>(), Arg.Any<string>(), Arg.Any<object?>())
            .Returns(Task.FromResult<IReadOnlyCollection<int>>([2]));
        conn.QueryAsync<AdmissionReadModel>(Arg.Any<Label>(), Arg.Any<CancellationToken>(), Arg.Any<string>(), Arg.Any<object?>())
            .Returns(Task.FromResult<IReadOnlyCollection<AdmissionReadModel>>([
                new AdmissionReadModel
                {
                    AdmissionId = Guid.NewGuid().ToString(),
                    KidFullName = "Emma",
                    Grade = "10",
                    Status = "Approved",
                    StartedAt = DateTimeOffset.UtcNow
                },
                new AdmissionReadModel
                {
                    AdmissionId = Guid.NewGuid().ToString(),
                    KidFullName = "Liam",
                    Grade = "5",
                    Status = "Submitted",
                    StartedAt = DateTimeOffset.UtcNow
                }
            ]));

        var handler = new GetStudentsQueryHandler(conn);
        var result = await handler.ExecuteQueryAsync(
            new GetStudentsQuery(page, limit, status, search), CancellationToken.None);

        result.TotalStudents.Should().Be(2);
        result.Students.Should().HaveCount(2);
        result.Students[0].Status.Should().Be("Active");
        result.Students[1].Status.Should().Be("Pending");
    }

    [Fact]
    public async Task GetStudentDetailsQueryHandler_InvalidIdOrNotFound_ReturnsNull()
    {
        var conn = CreateMockConnection();
        var handler = new GetStudentDetailsQueryHandler(conn);

        var invalid = await handler.ExecuteQueryAsync(new GetStudentDetailsQuery("BAD-ID"), CancellationToken.None);
        invalid.Should().BeNull();

        conn.QueryAsync<AdmissionReadModel>(Arg.Any<Label>(), Arg.Any<CancellationToken>(), Arg.Any<string>(), Arg.Any<object?>())
            .Returns(Task.FromResult<IReadOnlyCollection<AdmissionReadModel>>([]));

        var notFound = await handler.ExecuteQueryAsync(new GetStudentDetailsQuery("STU-2026-1234"), CancellationToken.None);
        notFound.Should().BeNull();
    }

    [Fact]
    public async Task GetStudentDetailsQueryHandler_MatchingId_ReturnsMappedDetails()
    {
        var conn = CreateMockConnection();
        var guid = Guid.NewGuid();
        var hash = Math.Abs(guid.GetHashCode()) % 9000 + 1000;
        var studentId = $"STU-2026-{hash}";

        var record = new AdmissionReadModel
        {
            AdmissionId = guid.ToString(),
            KidFullName = "Sophia Lee",
            KidDateOfBirth = new DateTime(2010, 4, 1, 0, 0, 0, DateTimeKind.Utc),
            Grade = "10",
            AcademicYear = "2026-2027",
            Status = "Approved",
            StartedAt = new DateTimeOffset(2026, 1, 15, 0, 0, 0, TimeSpan.Zero),
            Guardians = [new GuardianSummary("Grace Lee", "Mother", "+1-555-0199", "grace@ex.com", true)]
        };

        conn.QueryAsync<AdmissionReadModel>(Arg.Any<Label>(), Arg.Any<CancellationToken>(), Arg.Any<string>(), Arg.Any<object?>())
            .Returns(Task.FromResult<IReadOnlyCollection<AdmissionReadModel>>([record]));

        var handler = new GetStudentDetailsQueryHandler(conn);
        var details = await handler.ExecuteQueryAsync(new GetStudentDetailsQuery(studentId), CancellationToken.None);

        details.Should().NotBeNull();
        details!.Name.Should().Be("Sophia Lee");
        details.Status.Should().Be("ENROLLED");
        details.AcademicStanding.CurrentGrade.Should().Be("10th");
        details.AcademicStanding.AcademicYear.Should().Be("Sophomore Year");
        details.ParentalContact.GuardianName.Should().Be("Grace Lee");
        details.EnrollmentHistory.Should().HaveCount(2);
    }

    [Fact]
    public async Task StaffQueriesHandlers_ExecuteAll_ReturnExpectedResults()
    {
        var conn = CreateMockConnection();

        conn.QueryAsync<StaffReadModel>(Arg.Any<Label>(), Arg.Any<CancellationToken>(), Arg.Any<string>(), Arg.Any<object?>())
            .Returns(Task.FromResult<IReadOnlyCollection<StaffReadModel>>([
                new StaffReadModel { EmployeeId = "EMP-1", Name = "Alice", Username = "alice@school.edu" }
            ]));

        var profile = await new GetStaffProfileQueryHandler(conn)
            .ExecuteQueryAsync(new GetStaffProfileQuery("alice@school.edu"), CancellationToken.None);
        profile.Should().NotBeNull();
        profile!.EmployeeId.Should().Be("EMP-1");

        conn.QueryAsync<ClassReadModel>(Arg.Any<Label>(), Arg.Any<CancellationToken>(), Arg.Any<string>(), Arg.Any<object?>())
            .Returns(Task.FromResult<IReadOnlyCollection<ClassReadModel>>([
                new ClassReadModel { ClassId = Guid.NewGuid().ToString(), ClassName = "Math" }
            ]));

        var classes = await new GetStaffClassesQueryHandler(conn)
            .ExecuteQueryAsync(new GetStaffClassesQuery("EMP-1"), CancellationToken.None);
        classes.Should().HaveCount(1);

        conn.QueryAsync<NotificationReadModel>(Arg.Any<Label>(), Arg.Any<CancellationToken>(), Arg.Any<string>(), Arg.Any<object?>())
            .Returns(Task.FromResult<IReadOnlyCollection<NotificationReadModel>>([
                new NotificationReadModel { NotificationId = "N-1", Title = "Notice" }
            ]));

        var notifications = await new GetStaffNotificationsQueryHandler(conn)
            .ExecuteQueryAsync(new GetStaffNotificationsQuery("EMP-1"), CancellationToken.None);
        notifications.Should().HaveCount(1);

        conn.QueryAsync<AdmissionReadModel>(Arg.Any<Label>(), Arg.Any<CancellationToken>(), Arg.Any<string>(), Arg.Any<object?>())
            .Returns(Task.FromResult<IReadOnlyCollection<AdmissionReadModel>>([
                new AdmissionReadModel { AdmissionId = Guid.NewGuid().ToString(), KidFullName = "Emma", Grade = "3", StartedAt = DateTimeOffset.UtcNow }
            ]));

        var search = await new SearchDashboardQueryHandler(conn)
            .ExecuteQueryAsync(new SearchDashboardQuery("emma", "EMP-1"), CancellationToken.None);
        search.Students.Should().HaveCount(1);
        search.Teachers.Should().HaveCount(1);
    }
}
