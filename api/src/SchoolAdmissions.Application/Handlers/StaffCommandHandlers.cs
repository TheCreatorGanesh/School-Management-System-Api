using EventFlow.Commands;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Core.Aggregates;
using SchoolAdmissions.Core.Identities;

namespace SchoolAdmissions.Application.Handlers;

public sealed class CreateStaffCommandHandler
    : CommandHandler<StaffAggregate, StaffId, CreateStaffCommand>
{
    public override Task ExecuteAsync(
        StaffAggregate aggregate,
        CreateStaffCommand command,
        CancellationToken cancellationToken)
    {
        aggregate.Create(
            command.EmployeeId,
            command.Username,
            command.PasswordHash,
            command.AdminName,
            command.AdminEmail,
            command.AdminRole,
            command.AdminPhone,
            command.AdminDept,
            command.TwoFactorEnabled,
            command.LastPasswordReset,
            command.EmailAlerts,
            command.SystemMessages,
            command.WeeklySummary,
            command.ProfessionalBio,
            command.PhotoUrl,
            command.Status,
            command.OnboardedAt
        );
        return Task.CompletedTask;
    }
}

public sealed class UpdateStaffProfileCommandHandler
    : CommandHandler<StaffAggregate, StaffId, UpdateStaffProfileCommand>
{
    public override Task ExecuteAsync(
        StaffAggregate aggregate,
        UpdateStaffProfileCommand command,
        CancellationToken cancellationToken)
    {
        aggregate.UpdateProfile(
            command.AdminName,
            command.AdminEmail,
            command.AdminRole,
            command.AdminPhone,
            command.AdminDept
        );
        return Task.CompletedTask;
    }
}

public sealed class UpdateStaffNotificationsCommandHandler
    : CommandHandler<StaffAggregate, StaffId, UpdateStaffNotificationsCommand>
{
    public override Task ExecuteAsync(
        StaffAggregate aggregate,
        UpdateStaffNotificationsCommand command,
        CancellationToken cancellationToken)
    {
        aggregate.UpdateNotifications(
            command.EmailAlerts,
            command.SystemMessages,
            command.WeeklySummary
        );
        return Task.CompletedTask;
    }
}

public sealed class ChangePasswordCommandHandler
    : CommandHandler<StaffAggregate, StaffId, ChangePasswordCommand>
{
    public override Task ExecuteAsync(
        StaffAggregate aggregate,
        ChangePasswordCommand command,
        CancellationToken cancellationToken)
    {
        aggregate.ChangePassword(
            command.PasswordHash,
            command.LastPasswordReset
        );
        return Task.CompletedTask;
    }
}

