using Scalar.AspNetCore;
using SchoolAdmissions.Core.Exceptions;
using SchoolAdmissions.Infrastructure.DI;
using SchoolAdmissions.Infrastructure.Migrations;
using EventFlow.PostgreSql;
using EventFlow.PostgreSql.Connections;
using EventFlow.PostgreSql.EventStores;
using Microsoft.OpenApi;
using Microsoft.AspNetCore.Authorization;
using Swashbuckle.AspNetCore.SwaggerGen;

var builder = WebApplication.CreateBuilder(args);

// ── Logging ──────────────────────────────────────────────────────────────────
builder.Logging
    .ClearProviders()
    .AddConsole()
    .AddDebug();

// ── MVC ───────────────────────────────────────────────────────────────────────
builder.Services.AddControllers();

// ── CORS ─────────────────────────────────────────────────────────────────────
builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

// ── Authentication ───────────────────────────────────────────────────────────
var jwtSection = builder.Configuration.GetSection("Jwt");
var key = System.Text.Encoding.UTF8.GetBytes(jwtSection["Key"] ?? "StAcademicSchoolManagementSystemSecuredKey123!");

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
        ValidIssuer = jwtSection["Issuer"] ?? "http://localhost:8080",
        ValidAudience = jwtSection["Audience"] ?? "http://localhost:4200",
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

/*
// Add Swagger generator with JWT security support
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("BearerAuth", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Provide JWT Access Token. Do not add Bearer it will be added automatically"
    });

    options.OperationFilter<AuthorizeCheckOperationFilter>();
});
*/
// ── EventFlow + PostgreSQL ────────────────────────────────────────────────────
// This single call wires up:
//   • EventFlow resolver (internal IoC)
//   • PostgreSQL event store (the ONLY infrastructure dependency)
//   • All aggregates, events, commands, handlers, read models
//   • Bridges ICommandBus + IQueryProcessor into ASP.NET Core DI
builder.Services.AddSchoolAdmissionsEventFlow(builder.Configuration);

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
        options.SwaggerEndpoint("/openapi/v1.json",  "v1");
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
/*
/// <summary>
/// Operation filter to add Bearer security schemes to operations decorated with [Authorize] and not [AllowAnonymous].
/// </summary>
public class AuthorizeCheckOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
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
    }
}
*/
