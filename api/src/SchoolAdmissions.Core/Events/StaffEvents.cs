using EventFlow.Aggregates;
using SchoolAdmissions.Core.Aggregates;
using SchoolAdmissions.Core.Identities;

namespace SchoolAdmissions.Core.Events;

public sealed record StaffCreated(
    string EmployeeId,
    string Username,
    string Name,
    string Email,
    string Role,
    string Phone,
    string Dept,
    bool TwoFactorEnabled,
    string LastPasswordReset,
    bool EmailAlerts,
    bool SystemMessages,
    bool WeeklySummary,
    string? ProfessionalBio,
    string? PhotoUrl,
    string Status,
    DateTimeOffset OnboardedAt,
    bool MustResetPassword = true
) : IAggregateEvent<StaffAggregate, StaffId>;

public sealed record StaffProfileUpdated(
    string Name,
    string Email,
    string Role,
    string Phone,
    string Dept
) : IAggregateEvent<StaffAggregate, StaffId>;

public sealed record StaffNotificationsUpdated(
    bool EmailAlerts,
    bool SystemMessages,
    bool WeeklySummary
) : IAggregateEvent<StaffAggregate, StaffId>;

public sealed record StaffPasswordChanged(
    string LastPasswordReset
) : IAggregateEvent<StaffAggregate, StaffId>;

public sealed record StaffLoggedIn(
    DateTimeOffset LoginTime,
    string LoginIp
) : IAggregateEvent<StaffAggregate, StaffId>;

