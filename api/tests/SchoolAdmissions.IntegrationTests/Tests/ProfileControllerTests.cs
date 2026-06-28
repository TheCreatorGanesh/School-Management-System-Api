using System.Net;
using FluentAssertions;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.IntegrationTests.Fixtures;
using Xunit;

namespace SchoolAdmissions.IntegrationTests.Tests;

public sealed class ProfileControllerTests(RunningApiFixture fixture)
    : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task ProfileController_GetProfile_WithValidToken_ReturnsProfile()
    {
        var authHeader = await GetAuthHeaderAsync();

        var response = await Client.GetProfileAsync(authHeader);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Should().NotBeNull();
        response.Content!.Username.Should().Be("erodriguez_staff");
    }

    [Fact]
    public async Task ProfileController_GetProfile_WithoutToken_Returns401()
    {
        var response = await Client.GetProfileAsync(string.Empty);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ProfileController_UpdateProfile_WithValidToken_UpdatesProfile()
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
    public async Task ProfileController_GetClasses_WithValidToken_ReturnsClasses()
    {
        var authHeader = await GetAuthHeaderAsync();

        var response = await Client.GetClassesAsync(authHeader);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Should().NotBeNull();
    }

    [Fact]
    public async Task ProfileController_RequestClass_WithValidToken_CreatesPendingClassRequest()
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
}
