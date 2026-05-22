using FluentAssertions;
using SchoolAdmissions.Domain.ValueObjects;

namespace SchoolAdmissions.UnitTests.Domain;

/// <summary>
/// Tests for the <see cref="GuardianContact"/> value object factory method.
/// Covers argument validation and field normalization (email lowercase, trimming).
/// </summary>
public sealed class GuardianContactTests
{
    private static GuardianContact ValidGuardian(
        string fullName = "Sarah Johnson",
        string relationship = "Mother",
        string phone = "+1-555-0100",
        string email = "sarah@example.com",
        bool isPrimary = true) =>
        GuardianContact.Create(fullName, relationship, phone, email, isPrimary);

    // ── Happy-path ────────────────────────────────────────────────────────────

    [Fact]
    public void Create_WithValidData_ReturnsGuardianContact()
    {
        var guardian = ValidGuardian();

        guardian.FullName.Should().Be("Sarah Johnson");
        guardian.Relationship.Should().Be("Mother");
        guardian.PhoneNumber.Should().Be("+1-555-0100");
        guardian.Email.Should().Be("sarah@example.com");
        guardian.IsPrimary.Should().BeTrue();
    }

    [Fact]
    public void Create_NonPrimaryGuardian_SetsIsPrimaryFalse()
    {
        var guardian = ValidGuardian(isPrimary: false);

        guardian.IsPrimary.Should().BeFalse();
    }

    // ── Normalization: email is lowercased ────────────────────────────────────

    [Fact]
    public void Create_WithMixedCaseEmail_NormalizesToLowercase()
    {
        var guardian = ValidGuardian(email: "SARAH@EXAMPLE.COM");

        guardian.Email.Should().Be("sarah@example.com");
    }

    // ── Normalization: values are trimmed ────────────────────────────────────

    [Fact]
    public void Create_WithPaddedValues_TrimsCorrectly()
    {
        var guardian = ValidGuardian(
            fullName: "  Sarah Johnson  ",
            relationship: "  Mother  ",
            phone: "  +1-555-0100  ");

        guardian.FullName.Should().Be("Sarah Johnson");
        guardian.Relationship.Should().Be("Mother");
        guardian.PhoneNumber.Should().Be("+1-555-0100");
    }

    // ── Guards: blank arguments ───────────────────────────────────────────────

    [Theory]
    [InlineData("", "Mother", "+1-555-0100", "sarah@ex.com")]
    [InlineData("Sarah", "", "+1-555-0100", "sarah@ex.com")]
    [InlineData("Sarah", "Mother", "", "sarah@ex.com")]
    [InlineData("Sarah", "Mother", "+1-555-0100", "")]
    public void Create_WithBlankRequiredField_ThrowsArgumentException(
        string name, string rel, string phone, string email)
    {
        var act = () => GuardianContact.Create(name, rel, phone, email, true);

        act.Should().Throw<ArgumentException>();
    }

    // ── Value equality (record semantics) ─────────────────────────────────────

    [Fact]
    public void TwoGuardiansWithSameData_AreValueEqual()
    {
        var g1 = ValidGuardian();
        var g2 = ValidGuardian();

        g1.Should().Be(g2);
    }

    [Fact]
    public void TwoGuardiansWithDifferentEmail_AreNotEqual()
    {
        var g1 = ValidGuardian(email: "a@a.com");
        var g2 = ValidGuardian(email: "b@b.com");

        g1.Should().NotBe(g2);
    }
}
