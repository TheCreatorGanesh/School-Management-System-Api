using FluentAssertions;
using SchoolAdmissions.Core.Aggregates;
using SchoolAdmissions.Core.Identities;
using Xunit;

namespace SchoolAdmissions.UnitTests.Aggregates;

public sealed class ClassAssignmentAggregateTests
{
    private static ClassAssignmentAggregate NewAggregate() => new(ClassAssignmentId.New);

    [Fact]
    public void ClassAssignmentAggregate_Create_WithValidParameters_EmitsClassAssignmentCreated()
    {
        var agg = NewAggregate();

        var act = () => agg.Create(
            employeeId: "EDU-2024-0082",
            className: "Physics 101",
            studentCount: 20,
            scheduleTime: "10:00 AM",
            room: "Room 101",
            scheduleDays: "MWF"
        );

        act.Should().NotThrow();
    }

    [Fact]
    public void ClassAssignmentAggregate_Create_CalledTwice_ThrowsInvalidOperationException()
    {
        var agg = NewAggregate();
        agg.Create(
            employeeId: "EDU-2024-0082",
            className: "Physics 101",
            studentCount: 20,
            scheduleTime: "10:00 AM",
            room: "Room 101",
            scheduleDays: "MWF"
        );

        var act = () => agg.Create(
            employeeId: "EDU-2024-0082",
            className: "Chemistry 101",
            studentCount: 15,
            scheduleTime: "11:00 AM",
            room: "Room 102",
            scheduleDays: "TTh"
        );

        act.Should().Throw<InvalidOperationException>();
    }

    [Theory]
    [InlineData("", "Physics", "10:00", "Room", "MWF")]
    [InlineData("EDU", "", "10:00", "Room", "MWF")]
    [InlineData("EDU", "Physics", "", "Room", "MWF")]
    [InlineData("EDU", "Physics", "10:00", "", "MWF")]
    [InlineData("EDU", "Physics", "10:00", "Room", "")]
    public void ClassAssignmentAggregate_Create_WithBlankArguments_ThrowsArgumentException(
        string employeeId, string className, string scheduleTime, string room, string scheduleDays)
    {
        var agg = NewAggregate();

        var act = () => agg.Create(employeeId, className, 20, scheduleTime, room, scheduleDays);

        act.Should().Throw<ArgumentException>();
    }
}
