using FluentAssertions;
using SchoolAdmissions.Core.Exceptions;
using SchoolAdmissions.Core.ValueObjects;
using Xunit;

namespace SchoolAdmissions.UnitTests.Core;

public sealed class KidDetailsTests
{
    [Theory]
    [InlineData(3)]
    [InlineData(10)]
    [InlineData(18)]
    public void KidDetails_Create_WithValidAge_ReturnsKidDetails(int age)
    {
        var dob = DateTime.UtcNow.AddYears(-age);

        var act = () => KidDetails.Create("Emma Johnson", dob, "Grade 3");

        act.Should().NotThrow();
        var kid = KidDetails.Create("Emma Johnson", dob, "Grade 3");
        kid.FullName.Should().Be("Emma Johnson");
        kid.Grade.Should().Be("Grade 3");
        kid.CurrentAge.Should().Be(age);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void KidDetails_Create_WithAgeTooYoung_ThrowsInvalidAgeException(int age)
    {
        var dob = DateTime.UtcNow.AddYears(-age);

        var act = () => KidDetails.Create("Tiny Tim", dob, "PreK");

        act.Should().Throw<InvalidAgeException>()
            .WithMessage($"*{age}*3*18*");
    }

    [Theory]
    [InlineData(19)]
    [InlineData(21)]
    [InlineData(30)]
    public void KidDetails_Create_WithAgeTooOld_ThrowsInvalidAgeException(int age)
    {
        var dob = DateTime.UtcNow.AddYears(-age);

        var act = () => KidDetails.Create("Senior Student", dob, "Grade 12");

        act.Should().Throw<InvalidAgeException>()
            .WithMessage($"*{age}*3*18*");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void KidDetails_Create_WithBlankName_ThrowsArgumentException(string name)
    {
        var validDob = DateTime.UtcNow.AddYears(-8);

        var act = () => KidDetails.Create(name, validDob, "Grade 2");

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void KidDetails_Create_WithBlankGrade_ThrowsArgumentException()
    {
        var validDob = DateTime.UtcNow.AddYears(-8);

        var act = () => KidDetails.Create("Valid Name", validDob, "  ");

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void KidDetails_Create_WithLeadingTrailingSpaces_TrimsNameAndGrade()
    {
        var dob = DateTime.UtcNow.AddYears(-7);

        var kid = KidDetails.Create("  Alice  ", dob, "  Grade 1  ");

        kid.FullName.Should().Be("Alice");
        kid.Grade.Should().Be("Grade 1");
    }

    [Fact]
    public void KidDetails_CurrentAge_BirthdayNotYetThisYear_ReturnsCorrectAge()
    {
        var today = DateTime.UtcNow;
        var birthdayThisYear = today.AddDays(30);
        var dob = new DateTime(today.Year - 7, birthdayThisYear.Month, birthdayThisYear.Day);

        var kid = new KidDetails
        {
            FullName = "Test Kid",
            DateOfBirth = dob,
            Grade = "Grade 1"
        };

        kid.CurrentAge.Should().Be(6);
    }
}
