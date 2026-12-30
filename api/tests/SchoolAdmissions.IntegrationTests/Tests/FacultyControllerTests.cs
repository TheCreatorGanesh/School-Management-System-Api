using System.Net;
using FluentAssertions;
using SchoolAdmissions.IntegrationTests.Fixtures;
using SchoolAdmissions.IntegrationTests.TestData;
using Xunit;

namespace SchoolAdmissions.IntegrationTests.Tests;

public sealed class FacultyControllerTests(RunningApiFixture fixture)
    : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task FacultyController_Onboard_WithValidToken_CreatesStaffProfileAndSearchable()
    {
        var request = TestRequestFakers.FacultyOnboarding();

        var response = await FacultyClient.OnboardAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Content.Should().NotBeNull();
        response.Content!.StaffId.Should().NotBeNullOrWhiteSpace();
        response.Content.OnboardingStatus.Should().Be("Active");

        var searchResponse = await SearchClient.SearchAsync(request.TeacherName);
        searchResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        searchResponse.Content!.Teachers.Any(t => t.TeacherName == request.TeacherName).Should().BeTrue();
    }

    [Fact]
    public async Task FacultyController_GetTeachers_ReturnsPaginatedListAndRespectsFilters()
    {
        // Onboard a teacher with a unique name and department
        var request = TestRequestFakers.FacultyOnboarding();
        request.TeacherName = $"UniqueName {Guid.NewGuid():N}";
        request.TeacherDept = "Mathematics";

        var onboardResponse = await FacultyClient.OnboardAsync(request);
        onboardResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        // Get teachers list
        var listResponse = await FacultyClient.GetTeachersAsync(page: 1, limit: 10, department: "Mathematics", search: request.TeacherName);
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        listResponse.Content.Should().NotBeNull();
        listResponse.Content!.Teachers.Should().ContainSingle(t => t.Name == request.TeacherName);
        listResponse.Content.TotalTeachers.Should().BeGreaterOrEqualTo(1);
    }
}
