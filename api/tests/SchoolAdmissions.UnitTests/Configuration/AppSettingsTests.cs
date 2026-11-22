using FluentAssertions;
using SchoolAdmissions.Core.Configuration;
using Xunit;

namespace SchoolAdmissions.UnitTests.Configuration;

public sealed class AppSettingsTests
{
    [Fact]
    public void AppSettings_DefaultValues_AreValid()
    {
        var settings = new AppSettings
        {
            ConnectionStrings = new ConnectionStringsOptions
            {
                PostgreSQL = "Host=localhost;Port=5432;Database=SchoolManagement;Username=postgres;Password=secret"
            },
            Jwt = new JwtOptions
            {
                Key = "TestSecretKeyForTestingPurposes123!"
            },
            Firebase = new FirebaseOptions
            {
                ProjectId = "school-management-system-a4db0",
                ApiKey = "AIzaSyTestKey123",
                BypassSignatureValidation = false
            }
        };

        var act = () => settings.Validate();
        act.Should().NotThrow();
    }


    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void ConnectionStrings_EmptyPostgreSQL_ThrowsInvalidOperationException(string? invalidConn)
    {
        var options = new ConnectionStringsOptions();
        if (invalidConn != null)
        {
            options.PostgreSQL = invalidConn;
        }

        var act = () => _ = options.PostgreSQL;
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*'ConnectionStrings:PostgreSQL'*");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void JwtOptions_EmptyKey_ThrowsInvalidOperationException(string invalidKey)
    {
        var options = new JwtOptions { Key = invalidKey };

        var act = () => _ = options.Key;
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*'Jwt:Key'*");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void JwtOptions_EmptyIssuer_ThrowsInvalidOperationException(string invalidIssuer)
    {
        var options = new JwtOptions { Issuer = invalidIssuer };

        var act = () => _ = options.Issuer;
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*'Jwt:Issuer'*");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void JwtOptions_EmptyAudience_ThrowsInvalidOperationException(string invalidAudience)
    {
        var options = new JwtOptions { Audience = invalidAudience };

        var act = () => _ = options.Audience;
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*'Jwt:Audience'*");
    }

    [Fact]
    public void FirebaseOptions_EmptyApiKey_WhenSignatureValidationEnabled_ThrowsInvalidOperationException()
    {
        var options = new FirebaseOptions
        {
            BypassSignatureValidation = false,
            ApiKey = ""
        };

        var act = () => _ = options.ApiKey;
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*'Firebase:ApiKey'*");
    }

    [Fact]
    public void FirebaseOptions_EmptyApiKey_WhenBypassEnabled_DoesNotThrow()
    {
        var options = new FirebaseOptions
        {
            BypassSignatureValidation = true,
            ApiKey = ""
        };

        var act = () => _ = options.ApiKey;
        act.Should().NotThrow();
    }
}
