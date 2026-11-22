using EventFlow.PostgreSql;
using EventFlow.PostgreSql.EventStores;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using SchoolAdmissions.Core.Configuration;
using SchoolAdmissions.Core.Exceptions;
using SchoolAdmissions.Infrastructure.DI;
using SchoolAdmissions.Infrastructure.Migrations;

// ── Load .env file if present ────────────────────────────────────────────────
LoadDotEnv();

var builder = WebApplication.CreateBuilder(args);

// ── Configuration Binding ────────────────────────────────────────────────────
builder.Services.Configure<AppSettings>(builder.Configuration);
builder.Services.Configure<CorsOptions>(builder.Configuration.GetSection(CorsOptions.SectionName));
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.Configure<FirebaseOptions>(builder.Configuration.GetSection(FirebaseOptions.SectionName));

var appSettings = builder.Configuration.Get<AppSettings>() ?? new AppSettings();
builder.Services.AddSingleton(appSettings);

// ── Logging ──────────────────────────────────────────────────────────────────
builder.Logging
    .ClearProviders()
    .AddConsole()
    .AddDebug();

// ── MVC ───────────────────────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddHttpClient();

// ── CORS ─────────────────────────────────────────────────────────────────────
builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy", policy =>
    {
        policy.WithOrigins(appSettings.Cors.AllowedOrigins)
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

// ── Authentication ───────────────────────────────────────────────────────────
var key = System.Text.Encoding.UTF8.GetBytes(appSettings.Jwt.Key);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = appSettings.Jwt.Issuer,
        ValidAudience = appSettings.Jwt.Audience,
        IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(key)
    };
});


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

        // Define Bearer Security Scheme
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes.TryAdd("BearerAuth", new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Provide JWT Access Token. Do not add Bearer it will be added automatically"
        });

        return Task.CompletedTask;
    });

    options.AddOperationTransformer((operation, context, ct) =>
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        var hasAuthorize = metadata.Any(m => m is AuthorizeAttribute);
        var hasAllowAnonymous = metadata.Any(m => m is AllowAnonymousAttribute);

        if (hasAuthorize && !hasAllowAnonymous)
        {
            operation.Security ??= new List<OpenApiSecurityRequirement>();
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecuritySchemeReference("BearerAuth", context.Document),
                    new List<string>()
                }
            });
        }

        return Task.CompletedTask;
    });
});

// Add Swagger generator
builder.Services.AddSwaggerGen();

// ── EventFlow + PostgreSQL ────────────────────────────────────────────────────
// This single call wires up:
//   • EventFlow resolver (internal IoC)
//   • PostgreSQL event store (the ONLY infrastructure dependency)
//   • All aggregates, events, commands, handlers, read models
//   • Bridges ICommandBus + IQueryProcessor into ASP.NET Core DI
builder.Services.AddSchoolAdmissionsEventFlow(appSettings);

// ── Run PostgreSQL schema migration before server starts serving requests ─────
builder.Services.AddHostedService<DatabaseMigratorService>();
builder.Services.AddHostedService<SchoolAdmissions.API.Services.SeedingService>();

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

    // Enable Swagger UI
    // By default, this is available at /swagger
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        // This line changes the browser tab name
        options.DocumentTitle = "🎓 School Admissions API";
        // Point Swagger to the .NET 9+ OpenAPI JSON endpoint
        options.SwaggerEndpoint("/openapi/v1.json", "v1");
    });
}

app.UseHttpsRedirection();

app.UseCors("CorsPolicy");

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

app.UseAuthentication();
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
}).WithName("HealthCheck").WithTags("Infrastructure").WithSummary("Get service health status").WithDescription("Checks database connectivity and EventFlow infrastructure initialization, returning detailed dependencies status.");

app.Run();

// ── Environment Helpers ───────────────────────────────────────────────────────
static void LoadDotEnv()
{
    var candidates = new[]
    {
        Path.Combine(Directory.GetCurrentDirectory(), ".env"),
        Path.Combine(AppContext.BaseDirectory, ".env"),
        Path.Combine(Directory.GetCurrentDirectory(), "..", ".env"),
        Path.Combine(Directory.GetCurrentDirectory(), "..", "..", ".env"),
        Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", ".env")
    };

    foreach (var path in candidates)
    {
        if (File.Exists(path))
        {
            foreach (var line in File.ReadAllLines(path))
            {
                var trimmed = line.Trim();
                if (string.IsNullOrWhiteSpace(trimmed) || trimmed.StartsWith('#'))
                    continue;

                var separatorIndex = trimmed.IndexOf('=');
                if (separatorIndex > 0)
                {
                    var key = trimmed[..separatorIndex].Trim();
                    var val = trimmed[(separatorIndex + 1)..].Trim();
                    if ((val.StartsWith('"') && val.EndsWith('"')) || (val.StartsWith('\'') && val.EndsWith('\'')))
                    {
                        val = val[1..^1];
                    }
                    if (!string.IsNullOrEmpty(key))
                    {
                        Environment.SetEnvironmentVariable(key, val);
                    }
                }
            }
            break;
        }
    }
}
