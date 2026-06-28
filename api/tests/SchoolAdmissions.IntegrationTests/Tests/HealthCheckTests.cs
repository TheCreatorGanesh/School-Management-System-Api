using System.Net;
using FluentAssertions;
using SchoolAdmissions.IntegrationTests.Fixtures;
using Xunit;

namespace SchoolAdmissions.IntegrationTests.Tests;

public sealed class HealthCheckTests(RunningApiFixture fixture)
    : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task HealthCheck_Get_ReturnsOk()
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
}
