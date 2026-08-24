using EventFlow.Aggregates;
using SchoolAdmissions.Core.Events;
using SchoolAdmissions.Core.Identities;

namespace SchoolAdmissions.Core.Aggregates;

public sealed class StaffAggregate
    : AggregateRoot<StaffAggregate, StaffId>,
      IEmit<StaffCreated>,
      IEmit<StaffProfileUpdated>,
      IEmit<StaffNotificationsUpdated>,
      IEmit<StaffPasswordChanged>,
      IEmit<StaffLoggedIn>
{
    private string? _employeeId;
    private string? _username;
    private string? _adminName;
    private string? _adminEmail;
    private string? _adminRole;
    private string? _adminPhone;
    private string? _adminDept;
    private bool _twoFactorEnabled;
    private string? _lastPasswordReset;
    private bool _mustResetPassword = true;

    private bool _emailAlerts;
    private bool _systemMessages;
    private bool _weeklySummary;
    private string? _professionalBio;
    private string? _photoUrl;
    private string? _status;
    private DateTimeOffset _onboardedAt;
    private bool _isCreated;
    private DateTimeOffset? _lastLogin;
    private string? _lastLoginIp;

    public StaffAggregate(StaffId id) : base(id) { }

    public void Create(
        string employeeId,
        string username,
        string adminName,
        string adminEmail,
        string adminRole,
        string adminPhone,
        string adminDept,
        bool twoFactorEnabled,
        string lastPasswordReset,
        bool emailAlerts,
        bool systemMessages,
        bool weeklySummary,
        string? professionalBio,
        string? photoUrl,
        string status,
        DateTimeOffset onboardedAt)
    {
        if (_isCreated)
            throw new InvalidOperationException($"Staff member '{Id.Value}' is already created.");

        ArgumentException.ThrowIfNullOrWhiteSpace(employeeId, nameof(employeeId));
        ArgumentException.ThrowIfNullOrWhiteSpace(username, nameof(username));
        ArgumentException.ThrowIfNullOrWhiteSpace(adminName, nameof(adminName));
        ArgumentException.ThrowIfNullOrWhiteSpace(adminEmail, nameof(adminEmail));

        Emit(new StaffCreated(
            EmployeeId: employeeId.Trim(),
            Username: username.Trim().ToLowerInvariant(),
            AdminName: adminName.Trim(),
            AdminEmail: adminEmail.Trim().ToLowerInvariant(),
            AdminRole: adminRole?.Trim() ?? string.Empty,
            AdminPhone: adminPhone?.Trim() ?? string.Empty,
            AdminDept: adminDept?.Trim() ?? string.Empty,
            TwoFactorEnabled: twoFactorEnabled,
            LastPasswordReset: lastPasswordReset?.Trim() ?? "Today",
            EmailAlerts: emailAlerts,
            SystemMessages: systemMessages,
            WeeklySummary: weeklySummary,
            ProfessionalBio: professionalBio?.Trim(),
            PhotoUrl: photoUrl?.Trim(),
            Status: status?.Trim() ?? "Active",
            OnboardedAt: onboardedAt
        ));
    }

    public void UpdateProfile(
        string adminName,
        string adminEmail,
        string adminRole,
        string adminPhone,
        string adminDept)
    {
        if (!_isCreated)
            throw new InvalidOperationException($"Staff member '{Id.Value}' has not been created yet.");

        ArgumentException.ThrowIfNullOrWhiteSpace(adminName, nameof(adminName));
        ArgumentException.ThrowIfNullOrWhiteSpace(adminEmail, nameof(adminEmail));

        Emit(new StaffProfileUpdated(
            AdminName: adminName.Trim(),
            AdminEmail: adminEmail.Trim().ToLowerInvariant(),
            AdminRole: adminRole?.Trim() ?? string.Empty,
            AdminPhone: adminPhone?.Trim() ?? string.Empty,
            AdminDept: adminDept?.Trim() ?? string.Empty
        ));
    }

    public void UpdateNotifications(
        bool emailAlerts,
        bool systemMessages,
        bool weeklySummary)
    {
        if (!_isCreated)
            throw new InvalidOperationException($"Staff member '{Id.Value}' has not been created yet.");

        Emit(new StaffNotificationsUpdated(
            EmailAlerts: emailAlerts,
            SystemMessages: systemMessages,
            WeeklySummary: weeklySummary
        ));
    }

    public void Apply(StaffCreated e)
    {
        _isCreated = true;
        _employeeId = e.EmployeeId;
        _username = e.Username;
        _adminName = e.AdminName;
        _adminEmail = e.AdminEmail;
        _adminRole = e.AdminRole;
        _adminPhone = e.AdminPhone;
        _adminDept = e.AdminDept;
        _twoFactorEnabled = e.TwoFactorEnabled;
        _lastPasswordReset = e.LastPasswordReset;
        _emailAlerts = e.EmailAlerts;
        _systemMessages = e.SystemMessages;
        _weeklySummary = e.WeeklySummary;
        _professionalBio = e.ProfessionalBio;
        _photoUrl = e.PhotoUrl;
        _status = e.Status;
        _onboardedAt = e.OnboardedAt;
    }

    public void Apply(StaffProfileUpdated e)
    {
        _adminName = e.AdminName;
        _adminEmail = e.AdminEmail;
        _adminRole = e.AdminRole;
        _adminPhone = e.AdminPhone;
        _adminDept = e.AdminDept;
    }

    public void Apply(StaffNotificationsUpdated e)
    {
        _emailAlerts = e.EmailAlerts;
        _systemMessages = e.SystemMessages;
        _weeklySummary = e.WeeklySummary;
    }

    public void ChangePassword(string lastPasswordReset)
    {
        if (!_isCreated)
            throw new InvalidOperationException($"Staff member '{Id.Value}' has not been created yet.");

        ArgumentException.ThrowIfNullOrWhiteSpace(lastPasswordReset, nameof(lastPasswordReset));

        Emit(new StaffPasswordChanged(lastPasswordReset));
    }

    public void Apply(StaffPasswordChanged e)
    {
        _lastPasswordReset = e.LastPasswordReset;
        _mustResetPassword = false;
    }

    public void RecordLogin(DateTimeOffset loginTime, string loginIp)
    {
        if (!_isCreated)
            throw new InvalidOperationException($"Staff member '{Id.Value}' has not been created yet.");

        ArgumentException.ThrowIfNullOrWhiteSpace(loginIp, nameof(loginIp));

        Emit(new StaffLoggedIn(loginTime, loginIp));
    }

    public void Apply(StaffLoggedIn e)
    {
        _lastLogin = e.LoginTime;
        _lastLoginIp = e.LoginIp;
    }
}

