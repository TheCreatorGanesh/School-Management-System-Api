using System.ComponentModel.DataAnnotations.Schema;
using EventFlow.Aggregates;
using EventFlow.PostgreSql.ReadStores;
using EventFlow.ReadStores;
using SchoolAdmissions.Core.Aggregates;
using SchoolAdmissions.Core.Events;
using SchoolAdmissions.Core.Identities;

namespace SchoolAdmissions.Application.ReadModels;

[Table("staff")]
public sealed class StaffReadModel
    : PostgreSqlReadModel,
      IReadModel,
      IAmReadModelFor<StaffAggregate, StaffId, StaffCreated>,
      IAmReadModelFor<StaffAggregate, StaffId, StaffProfileUpdated>,
      IAmReadModelFor<StaffAggregate, StaffId, StaffNotificationsUpdated>,
      IAmReadModelFor<StaffAggregate, StaffId, StaffPasswordChanged>,
      IAmReadModelFor<StaffAggregate, StaffId, StaffLoggedIn>
{
    public string EmployeeId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string AdminName { get; set; } = string.Empty;
    public string AdminEmail { get; set; } = string.Empty;
    public string AdminRole { get; set; } = string.Empty;
    public string AdminPhone { get; set; } = string.Empty;
    public string AdminDept { get; set; } = string.Empty;
    public string LastPasswordReset { get; set; } = string.Empty;
    public bool TwoFactorEnabled { get; set; }
    public DateTime? LastLogin { get; set; }
    public string? LastLoginIp { get; set; }
    public bool MustResetPassword { get; set; } = true;

    public bool EmailAlerts { get; set; }
    public bool SystemMessages { get; set; }
    public bool WeeklySummary { get; set; }
    public string? ProfessionalBio { get; set; }
    public string? PhotoUrl { get; set; }
    public string Status { get; set; } = "Active";
    public DateTime OnboardedAt { get; set; }

    public void Apply(
        IReadModelContext context,
        IDomainEvent<StaffAggregate, StaffId, StaffCreated> domainEvent)
    {
        var e = domainEvent.AggregateEvent;
        var id = domainEvent.AggregateIdentity.Value;

        AggregateId = id;
        EmployeeId = e.EmployeeId;
        Username = e.Username;
        AdminName = e.AdminName;
        AdminEmail = e.AdminEmail;
        AdminRole = e.AdminRole;
        AdminPhone = e.AdminPhone;
        AdminDept = e.AdminDept;
        TwoFactorEnabled = e.TwoFactorEnabled;
        LastPasswordReset = e.LastPasswordReset;
        MustResetPassword = true;
        EmailAlerts = e.EmailAlerts;
        SystemMessages = e.SystemMessages;
        WeeklySummary = e.WeeklySummary;
        ProfessionalBio = e.ProfessionalBio;
        PhotoUrl = e.PhotoUrl;
        Status = e.Status;
        OnboardedAt = e.OnboardedAt.UtcDateTime;
        StampTimes(isCreate: true);
    }

    public void Apply(
        IReadModelContext context,
        IDomainEvent<StaffAggregate, StaffId, StaffProfileUpdated> domainEvent)
    {
        var e = domainEvent.AggregateEvent;
        AdminName = e.AdminName;
        AdminEmail = e.AdminEmail;
        AdminRole = e.AdminRole;
        AdminPhone = e.AdminPhone;
        AdminDept = e.AdminDept;
        StampTimes(isCreate: false);
    }

    public void Apply(
        IReadModelContext context,
        IDomainEvent<StaffAggregate, StaffId, StaffNotificationsUpdated> domainEvent)
    {
        var e = domainEvent.AggregateEvent;
        EmailAlerts = e.EmailAlerts;
        SystemMessages = e.SystemMessages;
        WeeklySummary = e.WeeklySummary;
        StampTimes(isCreate: false);
    }

    public void Apply(
        IReadModelContext context,
        IDomainEvent<StaffAggregate, StaffId, StaffPasswordChanged> domainEvent)
    {
        var e = domainEvent.AggregateEvent;
        LastPasswordReset = e.LastPasswordReset;
        MustResetPassword = false;
        StampTimes(isCreate: false);
    }

    public void Apply(
        IReadModelContext context,
        IDomainEvent<StaffAggregate, StaffId, StaffLoggedIn> domainEvent)
    {
        var e = domainEvent.AggregateEvent;
        LastLogin = e.LoginTime.UtcDateTime;
        LastLoginIp = e.LoginIp;
        StampTimes(isCreate: false);
    }

    private void StampTimes(bool isCreate)
    {
        var now = DateTimeOffset.UtcNow;
        if (isCreate && CreateTime == default)
            CreateTime = now;
        UpdatedTime = now;
    }
}

