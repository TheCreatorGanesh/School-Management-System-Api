using EventFlow.Aggregates;
using SchoolAdmissions.Core.Events;
using SchoolAdmissions.Core.Identities;

namespace SchoolAdmissions.Core.Aggregates;

public sealed class NotificationAggregate
    : AggregateRoot<NotificationAggregate, NotificationId>,
      IEmit<NotificationCreated>,
      IEmit<NotificationMarkedRead>
{
    private string? _employeeId;
    private string? _title;
    private string? _message;
    private string? _type;
    private DateTimeOffset _createdAt;
    private bool _read;
    private bool _isCreated;

    public NotificationAggregate(NotificationId id) : base(id) { }

    public void Create(
        string employeeId,
        string title,
        string message,
        string type,
        DateTimeOffset createdAt)
    {
        if (_isCreated)
            throw new InvalidOperationException($"Notification '{Id.Value}' is already created.");

        ArgumentException.ThrowIfNullOrWhiteSpace(employeeId, nameof(employeeId));
        ArgumentException.ThrowIfNullOrWhiteSpace(title, nameof(title));
        ArgumentException.ThrowIfNullOrWhiteSpace(message, nameof(message));
        ArgumentException.ThrowIfNullOrWhiteSpace(type, nameof(type));

        Emit(new NotificationCreated(
            NotificationId: Id.Value,
            EmployeeId: employeeId.Trim(),
            Title: title.Trim(),
            Message: message.Trim(),
            Type: type.Trim(),
            CreatedAt: createdAt
        ));
    }

    public void MarkAsRead()
    {
        if (!_isCreated)
            throw new InvalidOperationException($"Notification '{Id.Value}' has not been created yet.");

        if (_read) return; // already read

        Emit(new NotificationMarkedRead(Read: true));
    }

    public void Apply(NotificationCreated e)
    {
        _isCreated = true;
        _employeeId = e.EmployeeId;
        _title = e.Title;
        _message = e.Message;
        _type = e.Type;
        _createdAt = e.CreatedAt;
        _read = false;
    }

    public void Apply(NotificationMarkedRead e)
    {
        _read = e.Read;
    }
}
