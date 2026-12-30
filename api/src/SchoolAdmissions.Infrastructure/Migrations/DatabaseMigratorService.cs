using EventFlow.PostgreSql;
using EventFlow.PostgreSql.EventStores;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using SchoolAdmissions.Core.Configuration;

namespace SchoolAdmissions.Infrastructure.Migrations;

/// <summary>
/// Runs PostgreSQL schema migrations at startup: EventFlow event store, then the
/// <c>admission</c> read-model table (one row per student application).
/// </summary>
public sealed class DatabaseMigratorService(
    IPostgreSqlDatabaseMigrator migrator,
    AppSettings appSettings,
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
            EnsureDatabaseCreated(appSettings.ConnectionStrings.PostgreSQL);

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

    private void EnsureDatabaseCreated(string connectionString)
    {
        try
        {
            var builder = new NpgsqlConnectionStringBuilder(connectionString);
            var targetDb = builder.Database;
            if (string.IsNullOrWhiteSpace(targetDb) || string.Equals(targetDb, "postgres", StringComparison.OrdinalIgnoreCase))
                return;

            builder.Database = "postgres";
            using var conn = new NpgsqlConnection(builder.ConnectionString);
            conn.Open();

            using var checkCmd = conn.CreateCommand();
            checkCmd.CommandText = $"SELECT 1 FROM pg_database WHERE datname = '{targetDb}'";
            var exists = checkCmd.ExecuteScalar() != null;
            if (!exists)
            {
                logger.LogInformation("[{Service}] Database '{Database}' does not exist. Creating it...", nameof(DatabaseMigratorService), targetDb);
                using var createCmd = conn.CreateCommand();
                createCmd.CommandText = $"CREATE DATABASE \"{targetDb}\"";
                createCmd.ExecuteNonQuery();
                logger.LogInformation("[{Service}] Database '{Database}' created successfully.", nameof(DatabaseMigratorService), targetDb);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "[{Service}] Could not auto-create database '{ConnectionString}'. Proceeding with migration attempt...", nameof(DatabaseMigratorService), connectionString);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
