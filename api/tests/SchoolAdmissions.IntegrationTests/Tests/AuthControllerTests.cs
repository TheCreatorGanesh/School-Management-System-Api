using System.Net;
using FluentAssertions;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.IntegrationTests.Fixtures;
using Xunit;

namespace SchoolAdmissions.IntegrationTests.Tests;

public sealed class AuthControllerTests(RunningApiFixture fixture)
    : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task AuthController_Login_WithValidCredentials_ReturnsTokenAndProfile()
    {
        var response = await AuthClient.LoginAsync(new LoginRequest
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
    public async Task AuthController_Login_WithInvalidCredentials_Returns401()
    {
        var response = await AuthClient.LoginAsync(new LoginRequest
        {
            StaffId = "erodriguez_staff",
            Password = "wrongPassword"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
