using System.Net;
using FluentAssertions;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.IntegrationTests.Fixtures;
using Xunit;

namespace SchoolAdmissions.IntegrationTests.Tests;

public sealed class FacultyControllerTests(RunningApiFixture fixture)
    : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task FacultyController_Onboard_WithValidToken_CreatesStaffProfileAndSearchable()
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
