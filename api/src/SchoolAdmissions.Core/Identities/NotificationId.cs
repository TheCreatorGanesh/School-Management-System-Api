using EventFlow.Core;

namespace SchoolAdmissions.Core.Identities;

public sealed class NotificationId : Identity<NotificationId>
{
    public NotificationId(string value) : base(value) { }
}
