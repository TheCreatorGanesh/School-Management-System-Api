using EventFlow.PostgreSql;
using EventFlow.PostgreSql.EventStores;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace SchoolAdmissions.Infrastructure.Migrations;

/// <summary>
/// Runs PostgreSQL schema migrations at startup: EventFlow event store, then the
/// <c>admission</c> read-model table (one row per student application).
/// </summary>
public sealed class DatabaseMigratorService(
    IPostgreSqlDatabaseMigrator migrator,
    ILogger<DatabaseMigratorService> logger
) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "[{Service}] Running PostgreSQL schema migrations...",
            nameof(DatabaseMigratorService));

        try
        {
            EventFlowEventStoresPostgreSql.MigrateDatabase(migrator);

            // Applies embedded *.sql from this assembly (admission table DDL).
            migrator.MigrateDatabaseUsingEmbeddedScripts(
                typeof(DatabaseMigratorService).Assembly);

            logger.LogInformation(
                "[{Service}] Database migration completed successfully.",
                nameof(DatabaseMigratorService));
        }
        catch (Exception ex)
        {
            logger.LogCritical(ex,
                "[{Service}] Database migration FAILED. Application cannot start safely.",
                nameof(DatabaseMigratorService));

            throw;
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
