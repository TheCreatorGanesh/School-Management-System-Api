using EventFlow.PostgreSql;
using EventFlow.PostgreSql.Connections;
using EventFlow.PostgreSql.EventStores;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SchoolAdmissions.Infrastructure.Migrations;

/// <summary>
/// A hosted background service that runs PostgreSQL event-store schema migration
/// automatically at application startup, before the HTTP server begins serving requests.
///
/// The migration calls <c>EventFlowEventStoresPostgreSql.MigrateDatabase</c> which
/// idempotently applies all EventFlow SQL scripts (event log table, etc.).
///
/// Re-running against an already-migrated database is safe.
/// </summary>
public sealed class DatabaseMigratorService(
    IPostgreSqlDatabaseMigrator migrator,
    ILogger<DatabaseMigratorService> logger
) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "[{Service}] Running PostgreSQL EventFlow schema migration...",
            nameof(DatabaseMigratorService));

        try
        {
            // EventFlow 0.85.5 migration is synchronous.
            // EventFlowEventStoresPostgreSql.MigrateDatabase executes the embedded SQL scripts.
            EventFlowEventStoresPostgreSql.MigrateDatabase(migrator);

            logger.LogInformation(
                "[{Service}] Database migration completed successfully.",
                nameof(DatabaseMigratorService));
        }
        catch (Exception ex)
        {
            logger.LogCritical(ex,
                "[{Service}] Database migration FAILED. Application cannot start safely.",
                nameof(DatabaseMigratorService));

            // Fail fast — do not serve requests on a broken database schema
            throw;
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
