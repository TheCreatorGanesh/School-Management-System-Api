using System.ComponentModel.DataAnnotations.Schema;
using EventFlow.Aggregates;
using EventFlow.PostgreSql.ReadStores;
using EventFlow.ReadStores;
using SchoolAdmissions.Core.Aggregates;
using SchoolAdmissions.Core.Events;
using SchoolAdmissions.Core.Identities;

namespace SchoolAdmissions.Application.ReadModels;

[Table("notification")]
public sealed class NotificationReadModel
    : PostgreSqlReadModel,
      IReadModel,
      IAmReadModelFor<NotificationAggregate, NotificationId, NotificationCreated>,
      IAmReadModelFor<NotificationAggregate, NotificationId, NotificationMarkedRead>
{
    public string NotificationId { get; set; } = string.Empty;
    public string EmployeeId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool Read { get; set; }

    public void Apply(
        IReadModelContext context,
        IDomainEvent<NotificationAggregate, NotificationId, NotificationCreated> domainEvent)
    {
        var e = domainEvent.AggregateEvent;
        AggregateId = domainEvent.AggregateIdentity.Value;
        NotificationId = e.NotificationId;
        EmployeeId = e.EmployeeId;
        Title = e.Title;
        Message = e.Message;
        Type = e.Type;
        CreatedAt = e.CreatedAt.UtcDateTime;
        Read = false;
        StampTimes(isCreate: true);
    }

    public void Apply(
        IReadModelContext context,
        IDomainEvent<NotificationAggregate, NotificationId, NotificationMarkedRead> domainEvent)
    {
        Read = domainEvent.AggregateEvent.Read;
        StampTimes(isCreate: false);
    }

    private void StampTimes(bool isCreate)
    {
        var now = DateTimeOffset.UtcNow;
        if (isCreate && CreateTime == default)
            CreateTime = now;
        UpdatedTime = now;
    }
}
