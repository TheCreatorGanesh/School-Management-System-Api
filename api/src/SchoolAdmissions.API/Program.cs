using Scalar.AspNetCore;
using SchoolAdmissions.Domain.Exceptions;
using SchoolAdmissions.Infrastructure.DI;
using SchoolAdmissions.Infrastructure.Migrations;
using EventFlow.PostgreSql;
using EventFlow.PostgreSql.Connections;
using EventFlow.PostgreSql.EventStores;

var builder = WebApplication.CreateBuilder(args);

// ── Logging ──────────────────────────────────────────────────────────────────
builder.Logging
    .ClearProviders()
    .AddConsole()
    .AddDebug();

// ── MVC ───────────────────────────────────────────────────────────────────────
builder.Services.AddControllers();

// ── OpenAPI (built-in .NET 10 + Scalar UI) ───────────────────────────────────
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, ct) =>
    {
        document.Info = new()
        {
            Title = "School Admissions API",
            Version = "v1",
            Description =
                "Event-Sourced CQRS API for School Enrollment and Kids Admission. " +
                "Powered by EventFlow 0.85 + PostgreSQL on .NET 10. " +
                "All state is stored as an immutable append-only event log."
        };
        return Task.CompletedTask;
    });
});

// ── EventFlow + PostgreSQL ────────────────────────────────────────────────────
// Skipped in the "Testing" environment — the WebApplicationFactory in integration
// tests overrides these registrations via ConfigureTestServices with FilesEventStore.
if (!builder.Environment.IsEnvironment("Testing"))
{
    // This single call wires up:
    //   • EventFlow resolver (internal IoC)
    //   • PostgreSQL event store (the ONLY infrastructure dependency)
    //   • All aggregates, events, commands, handlers, read models
    //   • Bridges ICommandBus + IQueryProcessor into ASP.NET Core DI
    builder.Services.AddSchoolAdmissionsEventFlow(builder.Configuration);

    // ── Run PostgreSQL schema migration before server starts serving requests ─────
    builder.Services.AddHostedService<DatabaseMigratorService>();
}

var app = builder.Build();

// ── Middleware pipeline ───────────────────────────────────────────────────────
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                          // /openapi/v1.json
    app.MapScalarApiReference(options =>       // /scalar/v1
    {
        options.Title = "🎓 School Admissions API";
        options.Theme = ScalarTheme.DeepSpace;
    });
}

app.UseHttpsRedirection();

// ── Global domain exception safety-net ───────────────────────────────────────
// Catches any DomainException that bubbles past a controller action filter
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (DomainException ex)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new
        {
            error = "Domain Invariant Violation",
            detail = ex.Message,
            traceId = context.TraceIdentifier
        });
    }
});

app.UseAuthorization();
app.MapControllers();

// ── Health check endpoint ─────────────────────────────────────────────────────
app.MapGet("/health", (ILogger<Program> logger) =>
{
    try
    {
        var dependencies = new Dictionary<string, string>
        {
            { "database", "Unknown" },
            { "eventFlow", "Unknown" }
        };

        // Verify EventFlow infrastructure is available
        try
        {
            var commandBus = app.Services.GetRequiredService<EventFlow.ICommandBus>();
            var queryProcessor = app.Services.GetRequiredService<EventFlow.Queries.IQueryProcessor>();
            
            if (commandBus != null && queryProcessor != null)
            {
                dependencies["eventFlow"] = "Initialized";
                logger.LogInformation("[HealthCheck] EventFlow infrastructure verified");
            }
            else
            {
                dependencies["eventFlow"] = "Failed: Services not initialized";
            }
        }
        catch (Exception efEx)
        {
            logger.LogError(efEx, "[HealthCheck] EventFlow verification failed");
            dependencies["eventFlow"] = $"Failed: {efEx.Message}";
            
            return Results.Json(new
            {
                status = "Unhealthy",
                service = "SchoolAdmissions.API",
                version = "1.0.0",
                framework = "EventFlow 0.85.5 + PostgreSQL",
                timestamp = DateTimeOffset.UtcNow,
                dependencies,
                reason = "EventFlow infrastructure unavailable"
            }, statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        // Verify database connectivity and migrations
        if (!app.Environment.IsEnvironment("Testing"))
        {
            try
            {
                var migrator = app.Services.GetRequiredService<IPostgreSqlDatabaseMigrator>();
                
                // Use EventFlow's static migration method to verify database connectivity
                // This will throw an exception if the database is unreachable
                EventFlowEventStoresPostgreSql.MigrateDatabase(migrator);
                
                dependencies["database"] = "Connected & Migrated";
                logger.LogInformation("[HealthCheck] Database connectivity verified");
            }
            catch (Exception dbEx)
            {
                logger.LogError(dbEx, "[HealthCheck] Database connectivity check failed");
                
                return Results.Json(new
                {
                    status = "Unhealthy",
                    service = "SchoolAdmissions.API",
                    version = "1.0.0",
                    framework = "EventFlow 0.85.5 + PostgreSQL",
                    timestamp = DateTimeOffset.UtcNow,
                    dependencies,
                    reason = "Critical dependency unavailable"
                }, statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        }
        else
        {
            dependencies["database"] = "Skipped (Testing environment)";
        }

        return Results.Json(new
        {
            status = "Healthy",
            service = "SchoolAdmissions.API",
            version = "1.0.0",
            framework = "EventFlow 0.85.5 + PostgreSQL",
            timestamp = DateTimeOffset.UtcNow,
            dependencies
        });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "[HealthCheck] Unhandled exception in health check endpoint");
        
        return Results.Json(new
        {
            status = "Error",
            service = "SchoolAdmissions.API",
            version = "1.0.0",
            timestamp = DateTimeOffset.UtcNow,
            error = ex.Message
        }, statusCode: StatusCodes.Status500InternalServerError);
    }
}).WithName("HealthCheck").WithTags("Infrastructure");

app.Run();

// Expose Program for use with WebApplicationFactory<Program> in integration tests
public partial class Program { }
