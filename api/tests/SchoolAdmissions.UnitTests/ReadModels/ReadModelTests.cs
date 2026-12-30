using EventFlow.Aggregates;
using EventFlow.ReadStores;
using FluentAssertions;
using NSubstitute;
using SchoolAdmissions.Application.ReadModels;
using SchoolAdmissions.Core.Aggregates;
using SchoolAdmissions.Core.Events;
using SchoolAdmissions.Core.Identities;
using SchoolAdmissions.Core.ValueObjects;

namespace SchoolAdmissions.UnitTests.ReadModels;

public sealed class ReadModelTests
{
    private static IDomainEvent<TAggregate, TIdentity, TEvent> CreateDomainEvent<TAggregate, TIdentity, TEvent>(
        TIdentity identity,
        TEvent aggregateEvent)
        where TAggregate : IAggregateRoot<TIdentity>
        where TIdentity : EventFlow.Core.IIdentity
        where TEvent : IAggregateEvent<TAggregate, TIdentity>
    {
        var domainEvent = Substitute.For<IDomainEvent<TAggregate, TIdentity, TEvent>>();
        domainEvent.AggregateIdentity.Returns(identity);
        domainEvent.AggregateEvent.Returns(aggregateEvent);
        return domainEvent;
    }

    [Fact]
    public void AdmissionReadModel_ApplyLifecycleEvents_UpdatesProjection()
    {
        var model = new AdmissionReadModel();
        var context = Substitute.For<IReadModelContext>();
        var id = AdmissionId.New;
        var dob = new DateTime(2018, 5, 10, 0, 0, 0, DateTimeKind.Utc);
        var startedAt = DateTimeOffset.UtcNow;

        var startedEvent = new AdmissionApplicationStarted(
            KidDetails.Create("Emma Johnson", dob, "Grade 3"),
            "2025-2026",
            startedAt);
        model.Apply(context, CreateDomainEvent<AdmissionAggregate, AdmissionId, AdmissionApplicationStarted>(id, startedEvent));

        model.AdmissionId.Should().Be(id.Value);
        model.KidFullName.Should().Be("Emma Johnson");
        model.Grade.Should().Be("Grade 3");
        model.Status.Should().Be(ApplicationStatus.Draft.ToString());
        model.Guardians.Should().BeEmpty();
        model.CreateTime.Should().NotBe(default);

        var guardianEvent = new GuardianDetailsAdded(
            GuardianContact.Create("Sarah Johnson", "Mother", "+1-555-0100", "sarah@ex.com", true),
            DateTimeOffset.UtcNow);
        model.Apply(context, CreateDomainEvent<AdmissionAggregate, AdmissionId, GuardianDetailsAdded>(id, guardianEvent));

        model.Guardians.Should().HaveCount(1);
        model.Guardians[0].FullName.Should().Be("Sarah Johnson");

        var submittedAt = DateTimeOffset.UtcNow;
        model.Apply(context, CreateDomainEvent<AdmissionAggregate, AdmissionId, AdmissionApplicationSubmitted>(
            id, new AdmissionApplicationSubmitted(submittedAt)));
        model.Status.Should().Be(ApplicationStatus.Submitted.ToString());
        model.SubmittedAt.Should().Be(submittedAt);

        var reviewAt = DateTimeOffset.UtcNow;
        model.Apply(context, CreateDomainEvent<AdmissionAggregate, AdmissionId, AdmissionApplicationUnderReview>(
            id, new AdmissionApplicationUnderReview("officer-1", reviewAt)));
        model.Status.Should().Be(ApplicationStatus.UnderReview.ToString());
        model.ReviewingOfficerId.Should().Be("officer-1");

        var approvedAt = DateTimeOffset.UtcNow;
        model.Apply(context, CreateDomainEvent<AdmissionAggregate, AdmissionId, AdmissionApplicationApproved>(
            id, new AdmissionApplicationApproved("officer-2", "Approved", approvedAt)));
        model.Status.Should().Be(ApplicationStatus.Approved.ToString());
        model.DecidingOfficerId.Should().Be("officer-2");
        model.DecisionRemarks.Should().Be("Approved");
        model.DecidedAt.Should().Be(approvedAt);

        var rejectedAt = DateTimeOffset.UtcNow;
        model.Apply(context, CreateDomainEvent<AdmissionAggregate, AdmissionId, AdmissionApplicationRejected>(
            id, new AdmissionApplicationRejected("officer-3", "Missing docs", rejectedAt)));
        model.Status.Should().Be(ApplicationStatus.Rejected.ToString());
        model.DecidingOfficerId.Should().Be("officer-3");
        model.DecisionRemarks.Should().Be("Missing docs");
        model.DecidedAt.Should().Be(rejectedAt);
    }

    [Fact]
    public void ClassReadModel_ApplyCreated_MapsProperties()
    {
        var model = new ClassReadModel();
        var context = Substitute.For<IReadModelContext>();
        var id = ClassAssignmentId.New;

        var created = new ClassAssignmentCreated(
            id.Value, "EMP-001", "Math 101", 28, "09:00 AM", "Room 12", "Mon/Wed");
        model.Apply(context, CreateDomainEvent<ClassAssignmentAggregate, ClassAssignmentId, ClassAssignmentCreated>(id, created));

        model.AggregateId.Should().Be(id.Value);
        model.ClassId.Should().Be(id.Value);
        model.EmployeeId.Should().Be("EMP-001");
        model.ClassName.Should().Be("Math 101");
        model.StudentCount.Should().Be(28);
        model.ScheduleTime.Should().Be("09:00 AM");
        model.Room.Should().Be("Room 12");
        model.CreateTime.Should().NotBe(default);
    }

    [Fact]
    public void NotificationReadModel_ApplyCreatedAndMarkedRead_UpdatesState()
    {
        var model = new NotificationReadModel();
        var context = Substitute.For<IReadModelContext>();
        var id = NotificationId.New;
        var createdAt = DateTimeOffset.UtcNow;

        model.Apply(context, CreateDomainEvent<NotificationAggregate, NotificationId, NotificationCreated>(
            id, new NotificationCreated(id.Value, "EMP-001", "Title", "Body", "Info", createdAt)));

        model.NotificationId.Should().Be(id.Value);
        model.EmployeeId.Should().Be("EMP-001");
        model.Title.Should().Be("Title");
        model.Read.Should().BeFalse();

        model.Apply(context, CreateDomainEvent<NotificationAggregate, NotificationId, NotificationMarkedRead>(
            id, new NotificationMarkedRead(true)));

        model.Read.Should().BeTrue();
    }

    [Fact]
    public void StaffReadModel_ApplyAllEvents_UpdatesProjection()
    {
        var model = new StaffReadModel();
        var context = Substitute.For<IReadModelContext>();
        var id = StaffId.New;
        var onboardedAt = DateTimeOffset.UtcNow;

        var created = new StaffCreated(
            "EMP-01", "alice@school.edu", "Alice", "alice@school.edu", "Teacher",
            "555-1234", "Science", true, "2026-01-01", true, true, false,
            "Bio", "https://img", "Active", onboardedAt, true);
        model.Apply(context, CreateDomainEvent<StaffAggregate, StaffId, StaffCreated>(id, created));

        model.EmployeeId.Should().Be("EMP-01");
        model.Email.Should().Be("alice@school.edu");
        model.MustResetPassword.Should().BeTrue();

        model.Apply(context, CreateDomainEvent<StaffAggregate, StaffId, StaffProfileUpdated>(
            id, new StaffProfileUpdated("Alice Smith", "alice2@school.edu", "Lead Teacher", "555-9999", "Math")));
        model.Name.Should().Be("Alice Smith");
        model.Dept.Should().Be("Math");

        model.Apply(context, CreateDomainEvent<StaffAggregate, StaffId, StaffNotificationsUpdated>(
            id, new StaffNotificationsUpdated(false, false, true)));
        model.EmailAlerts.Should().BeFalse();
        model.WeeklySummary.Should().BeTrue();

        model.Apply(context, CreateDomainEvent<StaffAggregate, StaffId, StaffPasswordChanged>(
            id, new StaffPasswordChanged("2026-02-01")));
        model.LastPasswordReset.Should().Be("2026-02-01");
        model.MustResetPassword.Should().BeFalse();

        var loginTime = DateTimeOffset.UtcNow;
        model.Apply(context, CreateDomainEvent<StaffAggregate, StaffId, StaffLoggedIn>(
            id, new StaffLoggedIn(loginTime, "127.0.0.1")));
        model.LastLogin.Should().Be(loginTime.UtcDateTime);
        model.LastLoginIp.Should().Be("127.0.0.1");
    }
}
