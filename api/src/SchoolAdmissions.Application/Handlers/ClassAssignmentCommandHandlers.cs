using EventFlow.Commands;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Core.Aggregates;
using SchoolAdmissions.Core.Identities;

namespace SchoolAdmissions.Application.Handlers;

public sealed class CreateClassAssignmentCommandHandler
    : CommandHandler<ClassAssignmentAggregate, ClassAssignmentId, CreateClassAssignmentCommand>
{
    public override Task ExecuteAsync(
        ClassAssignmentAggregate aggregate,
        CreateClassAssignmentCommand command,
        CancellationToken cancellationToken)
    {
        aggregate.Create(
            command.EmployeeId,
            command.ClassName,
            command.StudentCount,
            command.ScheduleTime,
            command.Room,
            command.ScheduleDays
        );
        return Task.CompletedTask;
    }
}
