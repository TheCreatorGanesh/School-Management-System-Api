namespace SchoolAdmissions.Core.DTOs;

/// <summary>
/// Data transfer object representing a notification item for a staff member.
/// </summary>
public sealed class NotificationItem
{
    /// <summary>
    /// The unique identifier of the notification.
    /// </summary>
    /// <example>550e8400-e29b-41d4-a716-446655440000</example>
    public Guid Id { get; set; }

    /// <summary>
    /// The title or summary of the notification.
    /// </summary>
    /// <example>New Student Application</example>
    public required string Title { get; set; }

    /// <summary>
    /// The detailed message body of the notification.
    /// </summary>
    /// <example>James William Cooper has submitted a registration request for Grade 8.</example>
    public required string Message { get; set; }

    /// <summary>
    /// The type classification of the notification (e.g. info, warning, success, error).
    /// </summary>
    /// <example>info</example>
    public required string Type { get; set; }

    /// <summary>
    /// The timestamp when the notification was created.
    /// </summary>
    /// <example>2026-06-28T15:22:33Z</example>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Indicates whether the notification has been marked as read by the recipient.
    /// </summary>
    /// <example>false</example>
    public bool Read { get; set; }
}
