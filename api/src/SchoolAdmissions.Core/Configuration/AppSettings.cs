namespace SchoolAdmissions.Core.Configuration;

/// <summary>
/// Root application settings loaded from configuration (e.g. appsettings.json, environment variables).
/// </summary>
public sealed class AppSettings
{
    public const string SectionName = "AppSettings";

    public ConnectionStringsOptions ConnectionStrings { get; set; } = new();
    public CorsOptions Cors { get; set; } = new();
    public JwtOptions Jwt { get; set; } = new();
    public FirebaseOptions Firebase { get; set; } = new();
    public string AllowedHosts { get; set; } = "*";
}

public sealed class ConnectionStringsOptions
{
    public const string SectionName = "ConnectionStrings";

    public string PostgreSQL { get; set; } = string.Empty;
}

public sealed class CorsOptions
{
    public const string SectionName = "Cors";

    public string[] AllowedOrigins { get; set; } = ["http://localhost:4200"];
}

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = "StAcademicSchoolManagementSystemSecuredKey123!";
    public string Issuer { get; set; } = "http://localhost:8080";
    public string Audience { get; set; } = "http://localhost:4200";
}

public sealed class FirebaseOptions
{
    public const string SectionName = "Firebase";

    public string ProjectId { get; set; } = string.Empty;
    public bool BypassSignatureValidation { get; set; }
    public string ApiKey { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://identitytoolkit.googleapis.com/v1";
    public string SignInEndpoint { get; set; } = "https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword";
    public string UpdateEndpoint { get; set; } = "https://identitytoolkit.googleapis.com/v1/accounts:update";
    public string SendOobCodeEndpoint { get; set; } = "https://identitytoolkit.googleapis.com/v1/accounts:sendOobCode";
    public string ResetPasswordEndpoint { get; set; } = "https://identitytoolkit.googleapis.com/v1/accounts:resetPassword";

    public string GetSignInUrl() =>
        !string.IsNullOrWhiteSpace(SignInEndpoint)
            ? $"{SignInEndpoint}?key={ApiKey}"
            : $"{BaseUrl}/accounts:signInWithPassword?key={ApiKey}";

    public string GetUpdateUrl() =>
        !string.IsNullOrWhiteSpace(UpdateEndpoint)
            ? $"{UpdateEndpoint}?key={ApiKey}"
            : $"{BaseUrl}/accounts:update?key={ApiKey}";

    public string GetSendOobCodeUrl() =>
        !string.IsNullOrWhiteSpace(SendOobCodeEndpoint)
            ? $"{SendOobCodeEndpoint}?key={ApiKey}"
            : $"{BaseUrl}/accounts:sendOobCode?key={ApiKey}";

    public string GetResetPasswordUrl() =>
        !string.IsNullOrWhiteSpace(ResetPasswordEndpoint)
            ? $"{ResetPasswordEndpoint}?key={ApiKey}"
            : $"{BaseUrl}/accounts:resetPassword?key={ApiKey}";
}
