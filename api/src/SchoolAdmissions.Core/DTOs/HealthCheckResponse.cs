namespace SchoolAdmissions.Core.DTOs;

public sealed record HealthCheckResponse
{
    /// <summary>The overall health status</summary>
    /// <example>Healthy</example>
    public required string Status { get; init; }

    /// <summary>The service name</summary>
    /// <example>SchoolAdmissions.API</example>
    public required string Service { get; init; }

    /// <summary>The service version</summary>
    /// <example>1.0.0</example>
    public required string Version { get; init; }

    /// <summary>The framework version</summary>
    /// <example>.NET 6.0</example>
    public required string Framework { get; init; }

    /// <summary>The timestamp of the health check</summary>
    /// <example>2026-06-13T10:30:00Z</example>
    public required DateTimeOffset Timestamp { get; init; }

    /// <summary>The dependencies health status</summary>
    /// <example>{"Database":"Healthy","EventFlow":"Healthy"}</example>
    public required HealthCheckDependencies Dependencies { get; init; }

    /// <summary>Optional reason for unhealthy status</summary>
    /// <example>Database connection timeout</example>
    public string? Reason { get; init; }
}

public sealed record HealthCheckDependencies
{
    /// <summary>The database health status</summary>
    /// <example>Healthy</example>
    public required string Database { get; init; }

    /// <summary>The event flow health status</summary>
    /// <example>Healthy</example>
    public required string EventFlow { get; init; }
}
