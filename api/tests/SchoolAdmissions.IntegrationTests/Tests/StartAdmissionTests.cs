using System.Net;
using FluentAssertions;
using SchoolAdmissions.IntegrationTests.Fixtures;

namespace SchoolAdmissions.IntegrationTests.Tests;

/// <summary>
/// Integration tests for <c>POST /api/admissions/start</c>.
/// Verifies HTTP status codes, response body shape, and validation behaviour.
/// </summary>
public sealed class StartAdmissionTests(RunningApiFixture fixture)
    : IntegrationTestBase(fixture)
{
    // ── Health check ──────────────────────────────────────────────────────────

    [Fact]
    public async Task HealthCheck_ReturnsOk()
    {
        var response = await Client.GetHealthAsync();

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
        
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

    // ── Happy-path ────────────────────────────────────────────────────────────

    [Fact]
    public async Task StartAdmission_WithValidRequest_Returns201Created()
    {
        var request = ValidStartRequest();

        var response = await Client.StartAdmissionAsync(request);

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);
        response.Content.Should().NotBeNull();
    }

    [Fact]
    public async Task StartAdmission_ReturnsCorrectKidNameAndDraftStatus()
    {
        var validStartRequest = ValidStartRequest();
        var response = await Client.StartAdmissionAsync(validStartRequest);

        var body = response.Content!;
        body.KidFullName.Should().Be(validStartRequest.KidFullName);
        body.Status.Should().Be("Draft");
        body.AdmissionId.Should().NotBeNullOrWhiteSpace();
        body.StartedAt.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task StartAdmission_EachCall_ReturnsUniqueAdmissionId()
    {
        var r1 = await Client.StartAdmissionAsync(ValidStartRequest());
        var r2 = await Client.StartAdmissionAsync(ValidStartRequest());

        r1.Content!.AdmissionId.Should().NotBe(r2.Content!.AdmissionId);
    }

    // ── Age boundary invariants ───────────────────────────────────────────────

    [Theory]
    [InlineData(3)]  // lower boundary — valid
    [InlineData(18)] // upper boundary — valid
    public async Task StartAdmission_WithAgeBoundary_Returns201(int age)
    {
        var response = await Client.StartAdmissionAsync(ValidStartRequest(age));
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            // For debugging: what's the error?
            var content = response.Content;
            System.Console.WriteLine($"Age {age} returned error: {content}");
        }
        
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.Created);
    }

    [Theory]
    [InlineData(2)]  // one below lower boundary — invalid
    [InlineData(19)] // one above upper boundary — invalid
    public async Task StartAdmission_WithAgeOutOfRange_Returns400(int age)
    {
        var response = await Client.StartAdmissionAsync(ValidStartRequest(age));

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
    }

    // ── Request validation (model binding) ────────────────────────────────────

    [Fact]
    public async Task StartAdmission_WithInvalidAcademicYearFormat_Returns400()
    {
        // AcademicYear must match ^\d{4}-\d{4}$
        var request = ValidStartRequest() with { AcademicYear = "2025/26" };

        var response = await Client.StartAdmissionAsync(request);

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
    }
}
