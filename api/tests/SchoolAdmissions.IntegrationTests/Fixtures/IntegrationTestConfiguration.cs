using Microsoft.Extensions.Configuration;

namespace SchoolAdmissions.IntegrationTests.Fixtures;

/// <summary>
/// Resolves the API base URL for integration tests. The test host process does not
/// inherit environment variables from the API Docker container — only from the shell,
/// IDE launch profile, appsettings, or repo <c>docker/.env</c>.
/// </summary>
internal static class IntegrationTestConfiguration
{
    public const string ApiUrlEnvironmentVariableName = "SCHOOL_ADMISSIONS_API_URL";
    private const string DefaultBaseUrl = "http://localhost:5005";

    public static string ResolveBaseUrl()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var a = GetEnvironmentVariable(ApiUrlEnvironmentVariableName);
        var b = configuration[ApiUrlEnvironmentVariableName];
        var c = configuration["IntegrationTests:SCHOOL_ADMISSIONS_API_URL"];
        var d = TryResolveFromDockerEnvFile();
        var e = DefaultBaseUrl;

        return GetEnvironmentVariable(ApiUrlEnvironmentVariableName)
            ?? configuration[ApiUrlEnvironmentVariableName]
            ?? configuration["IntegrationTests:BaseUrl"]
            ?? TryResolveFromDockerEnvFile()
            ?? DefaultBaseUrl;
    }

    private static string? GetEnvironmentVariable(string name)
    {
        foreach (var target in new[]
                 {
                     EnvironmentVariableTarget.Process,
                     EnvironmentVariableTarget.User,
                     EnvironmentVariableTarget.Machine
                 })
        {
            var value = Environment.GetEnvironmentVariable(name, target);
            if (!string.IsNullOrWhiteSpace(value))
                return value.Trim().TrimEnd('/');
        }

        return null;
    }

    /// <summary>
    /// Reads <c>docker/.env</c> from the repo so local <c>API_PORT</c> / URL settings
    /// apply when running <c>dotnet test</c> on the host (not inside a container).
    /// </summary>
    private static string? TryResolveFromDockerEnvFile()
    {
        var envPath = FindDockerEnvFile();
        if (envPath is null)
            return null;

        var values = ParseDotEnvFile(envPath);

        if (values.TryGetValue(ApiUrlEnvironmentVariableName, out var explicitUrl)
            && !string.IsNullOrWhiteSpace(explicitUrl))
            return explicitUrl.Trim().TrimEnd('/');

        if (values.TryGetValue("API_PORT", out var port) && !string.IsNullOrWhiteSpace(port))
            return $"http://localhost:{port.Trim()}";

        return null;
    }

    private static string? FindDockerEnvFile()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "docker", ".env");
            if (File.Exists(candidate))
                return candidate;

            directory = directory.Parent;
        }

        return null;
    }

    private static Dictionary<string, string> ParseDotEnvFile(string path)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var rawLine in File.ReadAllLines(path))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
                continue;

            var separatorIndex = line.IndexOf('=');
            if (separatorIndex <= 0)
                continue;

            var key = line[..separatorIndex].Trim();
            var value = line[(separatorIndex + 1)..].Trim().Trim('"');
            values[key] = value;
        }

        return values;
    }
}
