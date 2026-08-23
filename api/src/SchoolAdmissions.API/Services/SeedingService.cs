using EventFlow;
using EventFlow.Queries;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Application.Queries;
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
                new GetStaffProfileQuery("theonenftminter"),
                cancellationToken);

            if (existingStaff == null)
            {
                logger.LogInformation("[SeedingService] Seeding default staff theonenftminter...");

                var staffId = StaffId.New;
                var passwordHash = PasswordHasher.HashPassword("securePassword123");

                var createCommand = new CreateStaffCommand(
                    staffId,
                    employeeId: "EDU-2024-0082",
                    username: "theonenftminter",
                    passwordHash: passwordHash,
                    adminName: "Dr. Elena Rodriguez",
                    adminEmail: "theonenftminter@gmail.com",
                    adminRole: "Senior Mathematics Faculty & Department Lead",
                    adminPhone: "#1145",
                    adminDept: "East Wing, Floor 3 Office E-308",
                    twoFactorEnabled: true,
                    lastPasswordReset: "Oct 12, 2023",
                    professionalBio: "Dedicated educator with 10 years of experience focusing on statistics and active learning.",
                    photoUrl: "https://example.com/profiles/e_rodriguez.jpg",
                    status: "Active",
                    onboardedAt: DateTimeOffset.UtcNow.AddYears(-2)
                );

                await commandBus.PublishAsync(createCommand, cancellationToken);

                // Seed default class assignment
                logger.LogInformation("[SeedingService] Seeding default class assignment...");
                var classId = ClassAssignmentId.With("classassignment-c9f64db2-df57-41ec-b873-6c70b809a76d");
                var assignClassCommand = new CreateClassAssignmentCommand(
                    classId,
                    employeeId: "EDU-2024-0082",
                    className: "Advanced Calculus",
                    studentCount: 28,
                    scheduleTime: "08:30 AM",
                    room: "Room 302",
                    scheduleDays: "Daily"
                );
                await commandBus.PublishAsync(assignClassCommand, cancellationToken);

                // Seed default notification
                logger.LogInformation("[SeedingService] Seeding default notification...");
                var notificationId = NotificationId.With("notification-4a2d36fa-6b8c-4f1e-9cfd-128da40eef92");
                var createNotificationCommand = new CreateNotificationCommand(
                    notificationId,
                    employeeId: "EDU-2024-0082",
                    title: "New Student Application",
                    message: "Timothy Vance has submitted a registration request for Grade 11.",
                    type: "info",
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
