using EventFlow.Commands;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Domain.Aggregates;
using SchoolAdmissions.Domain.Identities;

namespace SchoolAdmissions.Application.Handlers;

// ─────────────────────────────────────────────────────────────────────────────
// CommandHandler<TAggregate, TIdentity, TCommand> implementations.
//
// Each handler:
//   1. Receives the rehydrated aggregate from EventFlow's repository
//   2. Delegates to the aggregate's domain method (which enforces invariants)
//   3. Returns IExecutionResult to signal success or carry domain error info
//
// Handlers contain zero business logic — that belongs exclusively in the aggregate.
// ─────────────────────────────────────────────────────────────────────────────

public sealed class StartAdmissionCommandHandler
    : CommandHandler<AdmissionAggregate, AdmissionId, StartAdmissionCommand>
{
    public override Task ExecuteAsync(
        AdmissionAggregate aggregate,
        StartAdmissionCommand command,
        CancellationToken cancellationToken)
    {
        aggregate.StartApplication(command.KidDetails, command.AcademicYear);
        return Task.CompletedTask;
    }
}

public sealed class AddGuardianCommandHandler
    : CommandHandler<AdmissionAggregate, AdmissionId, AddGuardianCommand>
{
    public override Task ExecuteAsync(
        AdmissionAggregate aggregate,
        AddGuardianCommand command,
        CancellationToken cancellationToken)
    {
        aggregate.AddGuardian(command.Guardian);
        return Task.CompletedTask;
    }
}

public sealed class SubmitAdmissionCommandHandler
    : CommandHandler<AdmissionAggregate, AdmissionId, SubmitAdmissionCommand>
{
    public override Task ExecuteAsync(
        AdmissionAggregate aggregate,
        SubmitAdmissionCommand command,
        CancellationToken cancellationToken)
    {
        aggregate.SubmitApplication();
        return Task.CompletedTask;
    }
}

public sealed class StartReviewCommandHandler
    : CommandHandler<AdmissionAggregate, AdmissionId, StartReviewCommand>
{
    public override Task ExecuteAsync(
        AdmissionAggregate aggregate,
        StartReviewCommand command,
        CancellationToken cancellationToken)
    {
        aggregate.StartReview(command.OfficerId);
        return Task.CompletedTask;
    }
}

public sealed class ApproveAdmissionCommandHandler
    : CommandHandler<AdmissionAggregate, AdmissionId, ApproveAdmissionCommand>
{
    public override Task ExecuteAsync(
        AdmissionAggregate aggregate,
        ApproveAdmissionCommand command,
        CancellationToken cancellationToken)
    {
        aggregate.ApproveApplication(command.OfficerId, command.Remarks);
        return Task.CompletedTask;
    }
}

public sealed class RejectAdmissionCommandHandler
    : CommandHandler<AdmissionAggregate, AdmissionId, RejectAdmissionCommand>
{
    public override Task ExecuteAsync(
        AdmissionAggregate aggregate,
        RejectAdmissionCommand command,
        CancellationToken cancellationToken)
    {
        aggregate.RejectApplication(command.OfficerId, command.RejectionReason);
        return Task.CompletedTask;
    }
}
