using EventFlow.Aggregates;
using SchoolAdmissions.Core.Aggregates;
using SchoolAdmissions.Core.Identities;

namespace SchoolAdmissions.Core.Events;

public sealed record NotificationCreated(
    string NotificationId,
    string EmployeeId,
    string Title,
    string Message,
    string Type,
    DateTimeOffset CreatedAt
) : IAggregateEvent<NotificationAggregate, NotificationId>;

public sealed record NotificationMarkedRead(
    bool Read
) : IAggregateEvent<NotificationAggregate, NotificationId>;
