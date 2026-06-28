using System.Net;
using FluentAssertions;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Core.DTOs.Admission;
using SchoolAdmissions.IntegrationTests.Fixtures;
using Xunit;

namespace SchoolAdmissions.IntegrationTests.Tests;

public sealed class SchoolManagementApiTests(RunningApiFixture fixture)
    : IntegrationTestBase(fixture)
{
    private async Task<string> GetAuthHeaderAsync()
    {
        var loginResponse = await Client.LoginAsync(new LoginRequest
        {
            StaffId = "erodriguez_staff",
            Password = "securePassword123"
        });
        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        return $"Bearer {loginResponse.Content!.Token}";
    }

    [Fact]
    public async Task HealthCheck_ReturnsOk()
    {
        var response = await Client.GetHealthAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var health = response.Content;
        health.Should().NotBeNull();
        health!.Status.Should().Be("Healthy");
        health.Service.Should().Be("SchoolAdmissions.API");
        health.Version.Should().Be("1.0.0");
        health.Framework.Should().Contain("EventFlow");
        health.Framework.Should().Contain("PostgreSQL");
        health.Timestamp.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(5));
        health.Dependencies.Should().NotBeNull();
        health.Dependencies!.EventFlow.Should().Be("Initialized");
        health.Dependencies.Database.Should().Be("Connected & Migrated");
        health.Reason.Should().BeNull();
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsTokenAndProfile()
    {
        var response = await Client.LoginAsync(new LoginRequest
        {
            StaffId = "erodriguez_staff",
            Password = "securePassword123"
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Should().NotBeNull();
        response.Content!.Token.Should().NotBeNullOrWhiteSpace();
        response.Content.User.Username.Should().Be("erodriguez_staff");
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_Returns401()
    {
        var response = await Client.LoginAsync(new LoginRequest
        {
            StaffId = "erodriguez_staff",
            Password = "wrongPassword"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetProfile_WithValidToken_ReturnsProfile()
    {
        var authHeader = await GetAuthHeaderAsync();

        var response = await Client.GetProfileAsync(authHeader);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Should().NotBeNull();
        response.Content!.Username.Should().Be("erodriguez_staff");
    }

    [Fact]
    public async Task GetProfile_WithoutToken_Returns401()
    {
        var response = await Client.GetProfileAsync(string.Empty);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UpdateProfile_WithValidToken_UpdatesProfile()
    {
        var authHeader = await GetAuthHeaderAsync();

        var updateRequest = new ProfileUpdateRequest
        {
            AdminName = "Dr. Elena Rodriguez-Smith",
            AdminEmail = "e.rodriguez.smith@academic-high.edu",
            AdminPhone = "#9999",
            AdminDept = "West Wing, Floor 3 Office E-308",
            AdminRole = "Department Lead"
        };

        var response = await Client.UpdateProfileAsync(authHeader, updateRequest);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Should().NotBeNull();
        response.Content!.AdminName.Should().Be("Dr. Elena Rodriguez-Smith");
        response.Content.AdminEmail.Should().Be("e.rodriguez.smith@academic-high.edu");
    }

    [Fact]
    public async Task GetClasses_WithValidToken_ReturnsClasses()
    {
        var authHeader = await GetAuthHeaderAsync();

        var response = await Client.GetClassesAsync(authHeader);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Should().NotBeNull();
    }

    [Fact]
    public async Task RequestClass_WithValidToken_CreatesPendingClassRequest()
    {
        var authHeader = await GetAuthHeaderAsync();

        var request = new RequestClassAssignmentRequest
        {
            ClassName = "Algebra II",
            Room = "Room 105",
            ScheduleDays = "TTh",
            ScheduleTime = "10:30 AM"
        };

        var response = await Client.RequestClassAsync(authHeader, request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Content.Should().NotBeNull();
        response.Content!.Status.Should().Be("Pending");
        response.Content.RequestId.Should().NotBeEmpty();

        // Verify the class now shows up in the user's classes list
        var classesResponse = await Client.GetClassesAsync(authHeader);
        classesResponse.Content!.Any(c => c.ClassName == "Algebra II").Should().BeTrue();
    }

    [Fact]
    public async Task RegisterStudent_WithValidToken_CreatesPendingRegistrationAndNotification()
    {
        var authHeader = await GetAuthHeaderAsync();

        var request = new StudentRegistrationRequest
        {
            StudentName = "Timothy Vance Jr",
            StudentDob = DateTime.UtcNow.AddYears(-11),
            StudentGender = "Male",
            StudentGrade = "11",
            ParentName = "Timothy Vance Sr",
            ParentRelation = "Father",
            ParentPhone = "+1 (555) 123-4567",
            ParentEmail = "timothy.vance@gmail.com",
            PrevSchool = "Central Middle School",
            PrevGpa = 3.9f,
            PrevYear = "2026-2027"
        };

        var response = await Client.RegisterStudentAsync(authHeader, request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Content.Should().NotBeNull();
        response.Content!.Status.Should().Be("Pending Review");
        response.Content.RegistrationId.Should().NotBeEmpty();

        // Verify notification is created
        var notificationsResponse = await Client.GetNotificationsAsync(authHeader);
        notificationsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        notificationsResponse.Content!.Any(n => n.Message.Contains("Timothy Vance Jr")).Should().BeTrue();
    }

    [Fact]
    public async Task OnboardFaculty_WithValidToken_CreatesStaffProfileAndSearchable()
    {
        var authHeader = await GetAuthHeaderAsync();
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var teacherName = $"Professor Sarah Connor {uniqueId}";

        var request = new FacultyOnboardingRequest
        {
            TeacherName = teacherName,
            TeacherEmail = $"sarah.connor.{uniqueId}@academic-high.edu",
            TeacherRole = "PhD in Education",
            TeacherDept = "STEM Division",
            ContactNumber = "+1 (555) 987-6543",
            ProfessionalBio = "Highly focused teacher.",
            PhotoUrl = "https://example.com/sarah.jpg"
        };

        var response = await Client.OnboardFacultyAsync(authHeader, request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Content.Should().NotBeNull();
        response.Content!.StaffId.Should().NotBeNullOrWhiteSpace();
        response.Content.OnboardingStatus.Should().Be("Active");

        // Verify search finds the newly onboarded teacher
        var searchResponse = await Client.SearchAsync(authHeader, teacherName);
        searchResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        searchResponse.Content!.Teachers.Any(t => t.TeacherName == teacherName).Should().BeTrue();
    }
}
