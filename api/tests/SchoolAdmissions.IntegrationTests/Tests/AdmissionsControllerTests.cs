using System.Net;
using FluentAssertions;
using SchoolAdmissions.Core.DTOs.Admission;
using SchoolAdmissions.IntegrationTests.Fixtures;
using Xunit;

namespace SchoolAdmissions.IntegrationTests.Tests;

public sealed class AdmissionsControllerTests(RunningApiFixture fixture)
    : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task AdmissionsController_RegisterStudent_WithValidToken_CreatesPendingRegistrationAndNotification()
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
}
