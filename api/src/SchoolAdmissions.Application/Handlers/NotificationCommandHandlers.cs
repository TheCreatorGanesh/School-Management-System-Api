using EventFlow.Commands;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Core.Aggregates;
using SchoolAdmissions.Core.Identities;

namespace SchoolAdmissions.Application.Handlers;

public sealed class CreateNotificationCommandHandler
    : CommandHandler<NotificationAggregate, NotificationId, CreateNotificationCommand>
{
    public override Task ExecuteAsync(
        NotificationAggregate aggregate,
        CreateNotificationCommand command,
        CancellationToken cancellationToken)
    {
        aggregate.Create(
            command.EmployeeId,
            command.Title,
            command.Message,
            command.Type,
            command.CreatedAt
        );
        return Task.CompletedTask;
    }
}

public sealed class MarkNotificationReadCommandHandler
    : CommandHandler<NotificationAggregate, NotificationId, MarkNotificationReadCommand>
{
    public override Task ExecuteAsync(
        NotificationAggregate aggregate,
        MarkNotificationReadCommand command,
        CancellationToken cancellationToken)
    {
        aggregate.MarkAsRead();
        return Task.CompletedTask;
    }
}
