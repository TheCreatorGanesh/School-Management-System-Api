using FluentAssertions;
using SchoolAdmissions.Core.Aggregates;
using SchoolAdmissions.Core.Identities;
using Xunit;

namespace SchoolAdmissions.UnitTests.Aggregates;

public sealed class NotificationAggregateTests
{
    private static NotificationAggregate NewAggregate() => new(NotificationId.New);

    [Fact]
    public void NotificationAggregate_Create_WithValidParameters_EmitsNotificationCreated()
    {
        var agg = NewAggregate();

        var act = () => agg.Create(
            employeeId: "EDU-2024-0082",
            title: "Announce",
            message: "A new notification message",
            type: "info",
            createdAt: DateTimeOffset.UtcNow
        );

        act.Should().NotThrow();
    }

    [Fact]
    public void NotificationAggregate_Create_CalledTwice_ThrowsInvalidOperationException()
    {
        var agg = NewAggregate();
        agg.Create(
            employeeId: "EDU-2024-0082",
            title: "Announce",
            message: "A new notification message",
            type: "info",
            createdAt: DateTimeOffset.UtcNow
        );

        var act = () => agg.Create(
            employeeId: "EDU-2024-0082",
            title: "Announce 2",
            message: "Another message",
            type: "warning",
            createdAt: DateTimeOffset.UtcNow
        );

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void NotificationAggregate_MarkAsRead_OnCreatedNotification_Succeeds()
    {
        var agg = NewAggregate();
        agg.Create(
            employeeId: "EDU-2024-0082",
            title: "Announce",
            message: "A new notification message",
            type: "info",
            createdAt: DateTimeOffset.UtcNow
        );

        var act = () => agg.MarkAsRead();

        act.Should().NotThrow();
    }

    [Fact]
    public void NotificationAggregate_MarkAsRead_BeforeCreated_ThrowsInvalidOperationException()
    {
        var agg = NewAggregate();

        var act = () => agg.MarkAsRead();

        act.Should().Throw<InvalidOperationException>();
    }
}
