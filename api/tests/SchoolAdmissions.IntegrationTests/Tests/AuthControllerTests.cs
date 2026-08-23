using System.Net;
using FluentAssertions;
using SchoolAdmissions.IntegrationTests.Fixtures;
using SchoolAdmissions.IntegrationTests.TestData;
using Xunit;

namespace SchoolAdmissions.IntegrationTests.Tests;

public sealed class AuthControllerTests(RunningApiFixture fixture)
    : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task AuthController_Login_WithValidCredentials_ReturnsTokenAndProfile()
    {
        var request = TestRequestFakers.SeededStaffLogin();

        var response = await AuthClient.LoginAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Should().NotBeNull();
        response.Content!.Token.Should().NotBeNullOrWhiteSpace();
        response.Content.User.Username.Should().Be(request.StaffId);
    }

    [Fact]
    public async Task AuthController_Login_WithInvalidCredentials_Returns401()
    {
        var response = await AuthClient.LoginAsync(TestRequestFakers.InvalidLogin());

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
