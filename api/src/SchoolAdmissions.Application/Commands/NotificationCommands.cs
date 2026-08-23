using EventFlow.Commands;
using SchoolAdmissions.Core.Aggregates;
using SchoolAdmissions.Core.Identities;

namespace SchoolAdmissions.Application.Commands;

public sealed class CreateNotificationCommand(
    NotificationId aggregateId,
    string employeeId,
    string title,
    string message,
    string type,
    DateTimeOffset? createdAt = null
) : Command<NotificationAggregate, NotificationId>(aggregateId)
{
    public string EmployeeId { get; } = employeeId;
    public string Title { get; } = title;
    public string Message { get; } = message;
    public string Type { get; } = type;
    public DateTimeOffset CreatedAt { get; } = createdAt ?? DateTimeOffset.UtcNow;
}

public sealed class MarkNotificationReadCommand(
    NotificationId aggregateId
) : Command<NotificationAggregate, NotificationId>(aggregateId);
