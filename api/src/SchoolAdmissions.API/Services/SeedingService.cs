using EventFlow;
using EventFlow.Queries;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Application.Queries;
using SchoolAdmissions.Core.Constants;
using SchoolAdmissions.Core.Identities;
using SchoolAdmissions.Core.Utilities;

namespace SchoolAdmissions.API.Services;

public sealed class SeedingService(
    ICommandBus commandBus,
    IQueryProcessor queryProcessor,
    ILogger<SeedingService> logger
) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("[SeedingService] Checking if default staff needs to be seeded...");

        try
        {
            var existingStaff = await queryProcessor.ProcessAsync(
                new GetStaffProfileQuery(DefaultStaffConstants.Email),
                cancellationToken);

            if (existingStaff == null)
            {
                logger.LogInformation("[SeedingService] Seeding default staff {Email}...", DefaultStaffConstants.Email);

                var staffId = StaffId.New;

                var createCommand = new CreateStaffCommand(
                    staffId,
                    employeeId: DefaultStaffConstants.EmployeeId,
                    username: DefaultStaffConstants.Username,
                    name: DefaultStaffConstants.Name,
                    email: DefaultStaffConstants.Email,
                    role: DefaultStaffConstants.Role,
                    phone: DefaultStaffConstants.Phone,
                    dept: DefaultStaffConstants.Dept,
                    twoFactorEnabled: DefaultStaffConstants.TwoFactorEnabled,
                    lastPasswordReset: DefaultStaffConstants.LastPasswordReset,
                    professionalBio: DefaultStaffConstants.ProfessionalBio,
                    photoUrl: DefaultStaffConstants.PhotoUrl,
                    status: DefaultStaffConstants.Status,
                    onboardedAt: DateTimeOffset.UtcNow.AddYears(-2),
                    mustResetPassword: DefaultStaffConstants.MustResetPassword
                );

                await commandBus.PublishAsync(createCommand, cancellationToken);

                // Seed default class assignment
                logger.LogInformation("[SeedingService] Seeding default class assignment...");
                var classId = ClassAssignmentId.With(DefaultStaffConstants.DefaultClassAssignmentId);
                var assignClassCommand = new CreateClassAssignmentCommand(
                    classId,
                    employeeId: DefaultStaffConstants.EmployeeId,
                    className: DefaultStaffConstants.DefaultClassName,
                    studentCount: DefaultStaffConstants.DefaultClassStudentCount,
                    scheduleTime: DefaultStaffConstants.DefaultClassScheduleTime,
                    room: DefaultStaffConstants.DefaultClassRoom,
                    scheduleDays: DefaultStaffConstants.DefaultClassScheduleDays
                );
                await commandBus.PublishAsync(assignClassCommand, cancellationToken);

                // Seed default notification
                logger.LogInformation("[SeedingService] Seeding default notification...");
                var notificationId = NotificationId.With(DefaultStaffConstants.DefaultNotificationId);
                var createNotificationCommand = new CreateNotificationCommand(
                    notificationId,
                    employeeId: DefaultStaffConstants.EmployeeId,
                    title: DefaultStaffConstants.DefaultNotificationTitle,
                    message: DefaultStaffConstants.DefaultNotificationMessage,
                    type: DefaultStaffConstants.DefaultNotificationType,
                    createdAt: DateTimeOffset.UtcNow.AddMinutes(-30)
                );
                await commandBus.PublishAsync(createNotificationCommand, cancellationToken);

                logger.LogInformation("[SeedingService] Seeding completed successfully.");
            }
            else
            {
                logger.LogInformation("[SeedingService] Default staff already exists. Skipping seeding.");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "[SeedingService] Error occurred during seeding.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
