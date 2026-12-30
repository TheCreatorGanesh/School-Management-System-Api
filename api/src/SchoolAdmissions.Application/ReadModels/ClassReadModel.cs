using System.ComponentModel.DataAnnotations.Schema;
using EventFlow.Aggregates;
using EventFlow.PostgreSql.ReadStores;
using EventFlow.ReadStores;
using SchoolAdmissions.Core.Aggregates;
using SchoolAdmissions.Core.Events;
using SchoolAdmissions.Core.Identities;

namespace SchoolAdmissions.Application.ReadModels;

[Table("class")]
public sealed class ClassReadModel
    : PostgreSqlReadModel,
      IReadModel,
      IAmReadModelFor<ClassAssignmentAggregate, ClassAssignmentId, ClassAssignmentCreated>
{
    public string ClassId { get; set; } = string.Empty;
    public string EmployeeId { get; set; } = string.Empty;
    public string ClassName { get; set; } = string.Empty;
    public int StudentCount { get; set; }
    public string ScheduleTime { get; set; } = string.Empty;
    public string Room { get; set; } = string.Empty;
    public string ScheduleDays { get; set; } = string.Empty;

    public void Apply(
        IReadModelContext context,
        IDomainEvent<ClassAssignmentAggregate, ClassAssignmentId, ClassAssignmentCreated> domainEvent)
    {
        var e = domainEvent.AggregateEvent;
        AggregateId = domainEvent.AggregateIdentity.Value;
        ClassId = e.ClassId;
        EmployeeId = e.EmployeeId;
        ClassName = e.ClassName;
        StudentCount = e.StudentCount;
        ScheduleTime = e.ScheduleTime;
        Room = e.Room;
        StampTimes(isCreate: true);
    }

    private void StampTimes(bool isCreate)
    {
        var now = DateTimeOffset.UtcNow;
        if (isCreate && CreateTime == default)
            CreateTime = now;
        UpdatedTime = now;
    }
}
