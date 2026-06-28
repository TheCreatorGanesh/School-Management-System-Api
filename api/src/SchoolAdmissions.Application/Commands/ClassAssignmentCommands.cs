using EventFlow.Commands;
using SchoolAdmissions.Core.Aggregates;
using SchoolAdmissions.Core.Identities;

namespace SchoolAdmissions.Application.Commands;

public sealed class CreateClassAssignmentCommand(
    ClassAssignmentId aggregateId,
    string employeeId,
    string className,
    int studentCount,
    string scheduleTime,
    string room,
    string scheduleDays
) : Command<ClassAssignmentAggregate, ClassAssignmentId>(aggregateId)
{
    public string EmployeeId { get; } = employeeId;
    public string ClassName { get; } = className;
    public int StudentCount { get; } = studentCount;
    public string ScheduleTime { get; } = scheduleTime;
    public string Room { get; } = room;
    public string ScheduleDays { get; } = scheduleDays;
}
