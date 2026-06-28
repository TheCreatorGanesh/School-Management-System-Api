namespace SchoolAdmissions.Core.DTOs;

public sealed class NotificationItem
{
    public Guid Id { get; set; }
    public required string Title { get; set; }
    public required string Message { get; set; }
    public required string Type { get; set; } // info, warning, success, error
    public DateTimeOffset CreatedAt { get; set; }
    public bool Read { get; set; }
}
