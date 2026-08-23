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
}
