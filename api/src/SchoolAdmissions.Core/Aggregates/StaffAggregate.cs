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
    private string? _name;
    private string? _email;
    private string? _role;
    private string? _phone;
    private string? _dept;
    private bool _twoFactorEnabled;
    private string? _lastPasswordReset;
    private bool _mustResetPassword = true;

    public bool MustResetPassword => _mustResetPassword;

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
        string name,
        string email,
        string role,
        string phone,
        string dept,
        bool twoFactorEnabled,
        string lastPasswordReset,
        bool emailAlerts,
        bool systemMessages,
        bool weeklySummary,
        string? professionalBio,
        string? photoUrl,
        string status,
        DateTimeOffset onboardedAt,
        bool mustResetPassword = true)
    {
        if (_isCreated)
            throw new InvalidOperationException($"Staff member '{Id.Value}' is already created.");

        ArgumentException.ThrowIfNullOrWhiteSpace(employeeId, nameof(employeeId));
        ArgumentException.ThrowIfNullOrWhiteSpace(username, nameof(username));
        ArgumentException.ThrowIfNullOrWhiteSpace(name, nameof(name));
        ArgumentException.ThrowIfNullOrWhiteSpace(email, nameof(email));

        Emit(new StaffCreated(
            EmployeeId: employeeId.Trim(),
            Username: username.Trim().ToLowerInvariant(),
            Name: name.Trim(),
            Email: email.Trim().ToLowerInvariant(),
            Role: role?.Trim() ?? string.Empty,
            Phone: phone?.Trim() ?? string.Empty,
            Dept: dept?.Trim() ?? string.Empty,
            TwoFactorEnabled: twoFactorEnabled,
            LastPasswordReset: lastPasswordReset?.Trim() ?? "Today",
            EmailAlerts: emailAlerts,
            SystemMessages: systemMessages,
            WeeklySummary: weeklySummary,
            ProfessionalBio: professionalBio?.Trim(),
            PhotoUrl: photoUrl?.Trim(),
            Status: status?.Trim() ?? "Active",
            OnboardedAt: onboardedAt,
            MustResetPassword: mustResetPassword
        ));
    }

    public void UpdateProfile(
        string name,
        string email,
        string role,
        string phone,
        string dept)
    {
        if (!_isCreated)
            throw new InvalidOperationException($"Staff member '{Id.Value}' has not been created yet.");

        ArgumentException.ThrowIfNullOrWhiteSpace(name, nameof(name));
        ArgumentException.ThrowIfNullOrWhiteSpace(email, nameof(email));

        Emit(new StaffProfileUpdated(
            Name: name.Trim(),
            Email: email.Trim().ToLowerInvariant(),
            Role: role?.Trim() ?? string.Empty,
            Phone: phone?.Trim() ?? string.Empty,
            Dept: dept?.Trim() ?? string.Empty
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
        _name = e.Name;
        _email = e.Email;
        _role = e.Role;
        _phone = e.Phone;
        _dept = e.Dept;
        _twoFactorEnabled = e.TwoFactorEnabled;
        _lastPasswordReset = e.LastPasswordReset;
        _mustResetPassword = e.MustResetPassword;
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
        _name = e.Name;
        _email = e.Email;
        _role = e.Role;
        _phone = e.Phone;
        _dept = e.Dept;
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

