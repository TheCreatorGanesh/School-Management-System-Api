using FluentAssertions;
using SchoolAdmissions.Domain.Exceptions;
using SchoolAdmissions.Domain.ValueObjects;

namespace SchoolAdmissions.UnitTests.Domain;

/// <summary>
/// Tests for the <see cref="KidDetails"/> value object factory method.
/// Covers the age-boundary invariant: valid range is [3, 18] inclusive.
/// </summary>
public sealed class KidDetailsTests
{
    // ── Happy-path: boundary values ───────────────────────────────────────────

    [Theory]
    [InlineData(3)]
    [InlineData(10)]
    [InlineData(18)]
    public void Create_WithValidAge_ReturnsKidDetails(int age)
    {
        // Arrange
        var dob = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-age));

        // Act
        var act = () => KidDetails.Create("Emma Johnson", dob, "Grade 3");

        // Assert
        act.Should().NotThrow();
        var kid = KidDetails.Create("Emma Johnson", dob, "Grade 3");
        kid.FullName.Should().Be("Emma Johnson");
        kid.Grade.Should().Be("Grade 3");
        kid.CurrentAge.Should().Be(age);
    }

    // ── Invariant: too young ──────────────────────────────────────────────────

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Create_WithAgeTooYoung_ThrowsInvalidAgeException(int age)
    {
        var dob = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-age));

        var act = () => KidDetails.Create("Tiny Tim", dob, "PreK");

        act.Should().Throw<InvalidAgeException>()
            .WithMessage($"*{age}*3*18*");
    }

    // ── Invariant: too old ────────────────────────────────────────────────────

    [Theory]
    [InlineData(19)]
    [InlineData(21)]
    [InlineData(30)]
    public void Create_WithAgeTooOld_ThrowsInvalidAgeException(int age)
    {
        var dob = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-age));

        var act = () => KidDetails.Create("Senior Student", dob, "Grade 12");

        act.Should().Throw<InvalidAgeException>()
            .WithMessage($"*{age}*3*18*");
    }

    // ── Guard: null / empty name ──────────────────────────────────────────────

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankName_ThrowsArgumentException(string name)
    {
        var validDob = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-8));

        var act = () => KidDetails.Create(name, validDob, "Grade 2");

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_WithBlankGrade_ThrowsArgumentException()
    {
        var validDob = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-8));

        var act = () => KidDetails.Create("Valid Name", validDob, "  ");

        act.Should().Throw<ArgumentException>();
    }

    // ── Value: name is trimmed ────────────────────────────────────────────────

    [Fact]
    public void Create_WithLeadingTrailingSpaces_TrimsNameAndGrade()
    {
        var dob = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-7));

        var kid = KidDetails.Create("  Alice  ", dob, "  Grade 1  ");

        kid.FullName.Should().Be("Alice");
        kid.Grade.Should().Be("Grade 1");
    }

    // ── Age calculation: birthday not yet this year ───────────────────────────

    [Fact]
    public void CurrentAge_BirthdayNotYetThisYear_ReturnsCorrectAge()
    {
        // Force birthday to be always in the future within the year
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var birthdayThisYear = today.AddDays(30);
        // Use 7 years ago same month/day, but with future offset — so birthday hasn't happened yet
        var dob = new DateOnly(today.Year - 7, birthdayThisYear.Month, birthdayThisYear.Day);

        var kid = new KidDetails
        {
            FullName = "Test Kid",
            DateOfBirth = dob,
            Grade = "Grade 1"
        };

        // Birthday hasn't occurred this year yet → should be 6, not 7
        kid.CurrentAge.Should().Be(6);
    }
}
