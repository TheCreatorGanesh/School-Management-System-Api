namespace SchoolAdmissions.Core.DTOs;

public sealed record HealthCheckResponse(
    string Status,
    string Service,
    string Version,
    string Framework,
    DateTimeOffset Timestamp,
    HealthCheckDependencies Dependencies,
    string? Reason = null
);

public sealed record HealthCheckDependencies(
    string Database,
    string EventFlow
);