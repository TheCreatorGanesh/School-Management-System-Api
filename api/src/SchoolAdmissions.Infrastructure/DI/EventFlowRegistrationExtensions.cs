using EventFlow;
using EventFlow.AspNetCore.Extensions;
using EventFlow.Extensions;
using EventFlow.PostgreSql;
using EventFlow.PostgreSql.Connections;
using EventFlow.PostgreSql.EventStores;
using EventFlow.PostgreSql.Extensions;
using EventFlow.Queries;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Application.Handlers;
using SchoolAdmissions.Application.Queries;
using SchoolAdmissions.Application.ReadModels;
using SchoolAdmissions.Core.Aggregates;
using SchoolAdmissions.Core.Events;

namespace SchoolAdmissions.Infrastructure.DI;

/// <summary>
/// Bootstraps the EventFlow 0.85.5 pipeline and bridges the key services that
/// the ASP.NET Core API layer needs into Microsoft DI.
///
/// Storage swap guide:
///   Changing the event store requires modifying ONLY the two PostgreSQL lines
///   (ConfigurePostgreSql + UsePostgreSqlEventStore) in this file. The Domain
///   and Application projects have zero infrastructure dependencies.
/// </summary>
public static class EventFlowRegistrationExtensions
{
    public static IServiceCollection AddSchoolAdmissionsEventFlow(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("PostgreSQL")
            ?? throw new InvalidOperationException(
                "Missing 'ConnectionStrings:PostgreSQL' in configuration. " +
                "Please set it in appsettings.json or environment variables.");

        // ── EventFlow PostgreSQL configuration object (fluent builder) ────────
        var pgConfig = PostgreSqlConfiguration.New
            .SetConnectionString(connectionString);

        // ── Build the EventFlow resolver ──────────────────────────────────────
        var resolver = EventFlowOptions.New

            // ① The only infrastructure-specific line — back the event store with PostgreSQL
            .ConfigurePostgreSql(pgConfig)
            .UsePostgreSqlEventStore()

            // ② Domain events (scanned from Domain assembly — no aggregate root registration needed)
            .AddEvents(typeof(AdmissionApplicationStarted).Assembly)

            // ③ CQRS commands
            .AddCommands(typeof(StartAdmissionCommand).Assembly)

            // ④ Command handlers
            .AddCommandHandlers(typeof(StartAdmissionCommandHandler).Assembly)

            // ④b Query handlers
            .AddQueryHandlers(typeof(GetAllAdmissionsQueryHandler).Assembly)

            // ⑤ PostgreSQL read model — one row per admission in the admission table
            .UsePostgreSqlReadModel<AdmissionReadModel>()
            .UsePostgreSqlReadModel<StaffReadModel>()
            .UsePostgreSqlReadModel<ClassReadModel>()
            .UsePostgreSqlReadModel<NotificationReadModel>()

            // ⑥ Build the EventFlow internal resolver
            .CreateResolver(validateRegistrations: false);

        // ── Bridge essential services into ASP.NET Core DI ───────────────────
        services.AddSingleton(resolver);
        services.AddSingleton(resolver.Resolve<ICommandBus>());
        services.AddSingleton(resolver.Resolve<IQueryProcessor>());

        // Bridge the PostgreSQL database migrator for use by the startup migration service
        services.AddSingleton(resolver.Resolve<IPostgreSqlDatabaseMigrator>());

        // Register HttpContextAccessor for ASP.NET Core metadata correlation
        services.AddHttpContextAccessor();

        return services;
    }


}
