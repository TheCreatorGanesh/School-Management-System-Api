using FluentAssertions;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Application.Handlers;
using SchoolAdmissions.Core.Aggregates;
using SchoolAdmissions.Core.Identities;
using SchoolAdmissions.Core.ValueObjects;

namespace SchoolAdmissions.UnitTests.Handlers;

public sealed class CommandHandlerTests
{
    [Fact]
    public async Task AdmissionCommandHandlers_ExecuteLifecycle_EmitEvents()
    {
        var id = AdmissionId.New;
        var aggregate = new AdmissionAggregate(id);
        var kid = KidDetails.Create("Liam Smith", DateTime.UtcNow.AddYears(-9), "Grade 4");
        var guardian = GuardianContact.Create("Jane Smith", "Mother", "+1-555-0100", "jane@ex.com", true);

        await new StartAdmissionCommandHandler().ExecuteAsync(
            aggregate, new StartAdmissionCommand(id, kid, "2026-2027"), CancellationToken.None);
        aggregate.UncommittedEvents.Should().HaveCount(1);

        await new AddGuardianCommandHandler().ExecuteAsync(
            aggregate, new AddGuardianCommand(id, guardian), CancellationToken.None);
        aggregate.UncommittedEvents.Should().HaveCount(2);

        await new SubmitAdmissionCommandHandler().ExecuteAsync(
            aggregate, new SubmitAdmissionCommand(id), CancellationToken.None);
        aggregate.UncommittedEvents.Should().HaveCount(3);

        await new StartReviewCommandHandler().ExecuteAsync(
            aggregate, new StartReviewCommand(id, "officer-1"), CancellationToken.None);
        aggregate.UncommittedEvents.Should().HaveCount(4);

        await new ApproveAdmissionCommandHandler().ExecuteAsync(
            aggregate, new ApproveAdmissionCommand(id, "officer-1", "Good"), CancellationToken.None);
        aggregate.UncommittedEvents.Should().HaveCount(5);

        // Also test reject path on a separate aggregate
        var rejectId = AdmissionId.New;
        var rejectAgg = new AdmissionAggregate(rejectId);
        await new StartAdmissionCommandHandler().ExecuteAsync(
            rejectAgg, new StartAdmissionCommand(rejectId, kid, "2026-2027"), CancellationToken.None);
        await new AddGuardianCommandHandler().ExecuteAsync(
            rejectAgg, new AddGuardianCommand(rejectId, guardian), CancellationToken.None);
        await new SubmitAdmissionCommandHandler().ExecuteAsync(
            rejectAgg, new SubmitAdmissionCommand(rejectId), CancellationToken.None);
        await new StartReviewCommandHandler().ExecuteAsync(
            rejectAgg, new StartReviewCommand(rejectId, "officer-1"), CancellationToken.None);
        await new RejectAdmissionCommandHandler().ExecuteAsync(
            rejectAgg, new RejectAdmissionCommand(rejectId, "officer-1", "Incomplete"), CancellationToken.None);
        rejectAgg.UncommittedEvents.Should().HaveCount(5);
    }

    [Fact]
    public async Task ClassAssignmentCommandHandler_Execute_EmitsEvent()
    {
        var id = ClassAssignmentId.New;
        var aggregate = new ClassAssignmentAggregate(id);
        var cmd = new CreateClassAssignmentCommand(
            id, "EMP-1", "Physics", 25, "10:00 AM", "Lab 2", "Tue/Thu");

        await new CreateClassAssignmentCommandHandler().ExecuteAsync(aggregate, cmd, CancellationToken.None);

        aggregate.UncommittedEvents.Should().HaveCount(1);
    }

    [Fact]
    public async Task NotificationCommandHandlers_Execute_CreateAndMarkRead()
    {
        var id = NotificationId.New;
        var aggregate = new NotificationAggregate(id);

        await new CreateNotificationCommandHandler().ExecuteAsync(
            aggregate,
            new CreateNotificationCommand(id, "EMP-1", "Alert", "Message", "Warning", DateTimeOffset.UtcNow),
            CancellationToken.None);
        aggregate.UncommittedEvents.Should().HaveCount(1);

        await new MarkNotificationReadCommandHandler().ExecuteAsync(
            aggregate, new MarkNotificationReadCommand(id), CancellationToken.None);
        aggregate.UncommittedEvents.Should().HaveCount(2);
    }

    [Fact]
    public async Task StaffCommandHandlers_ExecuteAll_UpdateAggregate()
    {
        var id = StaffId.New;
        var aggregate = new StaffAggregate(id);

        await new CreateStaffCommandHandler().ExecuteAsync(
            aggregate,
            new CreateStaffCommand(
                id, "EMP-1", "bob@school.edu", "Bob", "bob@school.edu", "Teacher",
                "555-0001", "Math", false, "2026-01-01"),
            CancellationToken.None);
        aggregate.UncommittedEvents.Should().HaveCount(1);

        await new UpdateStaffProfileCommandHandler().ExecuteAsync(
            aggregate,
            new UpdateStaffProfileCommand(id, "Bob Jones", "bob2@school.edu", "Lead", "555-0002", "Science"),
            CancellationToken.None);
        aggregate.UncommittedEvents.Should().HaveCount(2);

        await new UpdateStaffNotificationsCommandHandler().ExecuteAsync(
            aggregate,
            new UpdateStaffNotificationsCommand(id, false, true, true),
            CancellationToken.None);
        aggregate.UncommittedEvents.Should().HaveCount(3);

        await new ChangePasswordCommandHandler().ExecuteAsync(
            aggregate,
            new ChangePasswordCommand(id, "2026-03-01"),
            CancellationToken.None);
        aggregate.MustResetPassword.Should().BeFalse();

        var loginTime = DateTimeOffset.UtcNow;
        await new RecordStaffLoginCommandHandler().ExecuteAsync(
            aggregate,
            new RecordStaffLoginCommand(id, loginTime, "10.0.0.1"),
            CancellationToken.None);
        aggregate.UncommittedEvents.Should().HaveCount(5);
    }
}
