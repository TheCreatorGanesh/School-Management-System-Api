using EventFlow.Aggregates;
using SchoolAdmissions.Core.Aggregates;
using SchoolAdmissions.Core.Identities;

namespace SchoolAdmissions.Core.Events;

public sealed record ClassAssignmentCreated(
    string ClassId,
    string EmployeeId,
    string ClassName,
    int StudentCount,
    string ScheduleTime,
    string Room,
    string ScheduleDays
) : IAggregateEvent<ClassAssignmentAggregate, ClassAssignmentId>;
