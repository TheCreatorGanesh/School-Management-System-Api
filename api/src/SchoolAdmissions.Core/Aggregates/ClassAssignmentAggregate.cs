using EventFlow.Aggregates;
using SchoolAdmissions.Core.Events;
using SchoolAdmissions.Core.Identities;

namespace SchoolAdmissions.Core.Aggregates;

public sealed class ClassAssignmentAggregate
    : AggregateRoot<ClassAssignmentAggregate, ClassAssignmentId>,
      IEmit<ClassAssignmentCreated>
{
    private string? _employeeId;
    private string? _className;
    private int _studentCount;
    private string? _scheduleTime;
    private string? _room;
    private string? _scheduleDays;
    private bool _isCreated;

    public ClassAssignmentAggregate(ClassAssignmentId id) : base(id) { }

    public void Create(
        string employeeId,
        string className,
        int studentCount,
        string scheduleTime,
        string room,
        string scheduleDays)
    {
        if (_isCreated)
            throw new InvalidOperationException($"Class assignment '{Id.Value}' is already created.");

        ArgumentException.ThrowIfNullOrWhiteSpace(employeeId, nameof(employeeId));
        ArgumentException.ThrowIfNullOrWhiteSpace(className, nameof(className));
        ArgumentException.ThrowIfNullOrWhiteSpace(scheduleTime, nameof(scheduleTime));
        ArgumentException.ThrowIfNullOrWhiteSpace(room, nameof(room));
        ArgumentException.ThrowIfNullOrWhiteSpace(scheduleDays, nameof(scheduleDays));

        Emit(new ClassAssignmentCreated(
            ClassId: Id.Value,
            EmployeeId: employeeId.Trim(),
            ClassName: className.Trim(),
            StudentCount: studentCount,
            ScheduleTime: scheduleTime.Trim(),
            Room: room.Trim(),
            ScheduleDays: scheduleDays.Trim()
        ));
    }

    public void Apply(ClassAssignmentCreated e)
    {
        _isCreated = true;
        _employeeId = e.EmployeeId;
        _className = e.ClassName;
        _studentCount = e.StudentCount;
        _scheduleTime = e.ScheduleTime;
        _room = e.Room;
        _scheduleDays = e.ScheduleDays;
    }
}
