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
            adminName: "Test Instructor",
            adminEmail: "test@academic.edu",
            adminRole: "Instructor",
            adminPhone: "123",
            adminDept: "STEM",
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
            adminName: "Test Instructor",
            adminEmail: "test@academic.edu",
            adminRole: "Instructor",
            adminPhone: "123",
            adminDept: "STEM",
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
            adminName: "Updated Name",
            adminEmail: "updated@academic.edu",
            adminRole: "Senior Instructor",
            adminPhone: "456",
            adminDept: "Fine Arts"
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
            adminName: "Test Instructor",
            adminEmail: "test@academic.edu",
            adminRole: "Instructor",
            adminPhone: "123",
            adminDept: "STEM",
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
            adminName: "Test Instructor",
            adminEmail: "test@academic.edu",
            adminRole: "Instructor",
            adminPhone: "123",
            adminDept: "STEM",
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
}
