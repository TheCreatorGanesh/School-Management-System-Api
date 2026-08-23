using System.Net;
using FluentAssertions;
using SchoolAdmissions.IntegrationTests.Fixtures;
using SchoolAdmissions.IntegrationTests.TestData;
using Xunit;

namespace SchoolAdmissions.IntegrationTests.Tests;

public sealed class AdmissionsControllerTests(RunningApiFixture fixture)
    : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task AdmissionsController_RegisterStudent_WithValidToken_CreatesPendingRegistrationAndNotification()
    {
        var request = TestRequestFakers.StudentRegistration();

        var response = await AdmissionsClient.RegisterStudentAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Content.Should().NotBeNull();
        response.Content!.Status.Should().Be("Pending Review");
        response.Content.RegistrationId.Should().NotBeEmpty();

        var notificationsResponse = await NotificationsClient.GetNotificationsAsync();
        notificationsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        notificationsResponse.Content!.Any(n => n.Message.Contains(request.StudentName)).Should().BeTrue();
    }
}
