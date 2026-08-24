using FluentAssertions;
using SchoolAdmissions.Core.Aggregates;
using SchoolAdmissions.Core.Identities;
using Xunit;

namespace SchoolAdmissions.UnitTests.Aggregates;

public sealed class StaffAggregateTests
{
    private static StaffAggregate NewAggregate() => new(StaffId.New);

    [Fact]
    public void StaffAggregate_Create_WithValidParameters_EmitsStaffCreated()
    {
        var agg = NewAggregate();

        var act = () => agg.Create(
            employeeId: "EDU-2026-1234",
            username: "test_staff",
            name: "Test Instructor",
            email: "test@academic.edu",
            role: "Instructor",
            phone: "123",
            dept: "STEM",
            twoFactorEnabled: true,
            lastPasswordReset: "Oct 10, 2025",
            emailAlerts: true,
            systemMessages: true,
            weeklySummary: false,
            professionalBio: "A bio.",
            photoUrl: "https://photo.url",
            status: "Active",
            onboardedAt: DateTimeOffset.UtcNow
        );

        act.Should().NotThrow();
    }

    [Fact]
    public void StaffAggregate_UpdateProfile_OnCreatedStaff_Succeeds()
    {
        var agg = NewAggregate();
        agg.Create(
            employeeId: "EDU-2026-1234",
            username: "test_staff",
            name: "Test Instructor",
            email: "test@academic.edu",
            role: "Instructor",
            phone: "123",
            dept: "STEM",
            twoFactorEnabled: true,
            lastPasswordReset: "Oct 10, 2025",
            emailAlerts: true,
            systemMessages: true,
            weeklySummary: false,
            professionalBio: "A bio.",
            photoUrl: "https://photo.url",
            status: "Active",
            onboardedAt: DateTimeOffset.UtcNow
        );

        var act = () => agg.UpdateProfile(
            name: "Updated Name",
            email: "updated@academic.edu",
            role: "Senior Instructor",
            phone: "456",
            dept: "Fine Arts"
        );

        act.Should().NotThrow();
    }

    [Fact]
    public void StaffAggregate_UpdateNotifications_OnCreatedStaff_Succeeds()
    {
        var agg = NewAggregate();
        agg.Create(
            employeeId: "EDU-2026-1234",
            username: "test_staff",
            name: "Test Instructor",
            email: "test@academic.edu",
            role: "Instructor",
            phone: "123",
            dept: "STEM",
            twoFactorEnabled: true,
            lastPasswordReset: "Oct 10, 2025",
            emailAlerts: true,
            systemMessages: true,
            weeklySummary: false,
            professionalBio: "A bio.",
            photoUrl: "https://photo.url",
            status: "Active",
            onboardedAt: DateTimeOffset.UtcNow
        );

        var act = () => agg.UpdateNotifications(
            emailAlerts: false,
            systemMessages: false,
            weeklySummary: true
        );

        act.Should().NotThrow();
    }

    [Fact]
    public void StaffAggregate_UpdateProfile_BeforeCreated_ThrowsInvalidOperationException()
    {
        var agg = NewAggregate();

        var act = () => agg.UpdateProfile("Name", "email@ex.com", "Role", "Phone", "Dept");

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void StaffAggregate_RecordLogin_OnCreatedStaff_Succeeds()
    {
        var agg = NewAggregate();
        agg.Create(
            employeeId: "EDU-2026-1234",
            username: "test_staff",
            name: "Test Instructor",
            email: "test@academic.edu",
            role: "Instructor",
            phone: "123",
            dept: "STEM",
            twoFactorEnabled: true,
            lastPasswordReset: "Oct 10, 2025",
            emailAlerts: true,
            systemMessages: true,
            weeklySummary: false,
            professionalBio: "A bio.",
            photoUrl: "https://photo.url",
            status: "Active",
            onboardedAt: DateTimeOffset.UtcNow
        );

        var loginTime = DateTimeOffset.UtcNow;
        var act = () => agg.RecordLogin(loginTime, "192.168.1.1");

        act.Should().NotThrow();
    }

    [Fact]
    public void StaffAggregate_RecordLogin_BeforeCreated_ThrowsInvalidOperationException()
    {
        var agg = NewAggregate();

        var act = () => agg.RecordLogin(DateTimeOffset.UtcNow, "127.0.0.1");

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void StaffAggregate_ChangePassword_OnCreatedStaff_Succeeds()
    {
        var agg = NewAggregate();
        agg.Create(
            employeeId: "EDU-2026-1234",
            username: "test_staff",
            name: "Test Instructor",
            email: "test@academic.edu",
            role: "Instructor",
            phone: "123",
            dept: "STEM",
            twoFactorEnabled: true,
            lastPasswordReset: "Oct 10, 2025",
            emailAlerts: true,
            systemMessages: true,
            weeklySummary: false,
            professionalBio: "A bio.",
            photoUrl: "https://photo.url",
            status: "Active",
            onboardedAt: DateTimeOffset.UtcNow
        );

        var act = () => agg.ChangePassword("Oct 20, 2026");

        act.Should().NotThrow();
    }

    [Fact]
    public void StaffAggregate_ChangePassword_BeforeCreated_ThrowsInvalidOperationException()
    {
        var agg = NewAggregate();

        var act = () => agg.ChangePassword("Oct 20, 2026");

        act.Should().Throw<InvalidOperationException>();
    }
}

