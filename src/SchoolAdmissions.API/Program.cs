using Scalar.AspNetCore;
using SchoolAdmissions.Domain.Exceptions;
using SchoolAdmissions.Infrastructure.DI;
using SchoolAdmissions.Infrastructure.Migrations;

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
app.MapGet("/health", () => Results.Ok(new
{
    status = "Healthy",
    service = "SchoolAdmissions.API",
    version = "1.0.0",
    framework = "EventFlow 0.85.5 + PostgreSQL",
    timestamp = DateTimeOffset.UtcNow
})).WithName("HealthCheck").WithTags("Infrastructure");

app.Run();

// Expose Program for use with WebApplicationFactory<Program> in integration tests
public partial class Program { }
