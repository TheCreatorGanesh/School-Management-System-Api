namespace SchoolAdmissions.Domain.Exceptions;

/// <summary>
/// Base class for all domain-level invariant violations in the School Admissions bounded context.
/// Separates domain logic errors from infrastructure / application errors so callers
/// can distinguish recoverable (400-class) failures from unexpected (500-class) ones.
/// </summary>
public abstract class DomainException(string message) : Exception(message);

// ─────────────────────────────────────────────────────────────────────────────
// Concrete invariant exception types
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>
/// Thrown when the child applicant's age falls outside the permitted [3, 18] range.
/// </summary>
public sealed class InvalidAgeException(int actualAge, int minAge, int maxAge)
    : DomainException(
        $"Applicant age {actualAge} is outside the permitted range of {minAge}–{maxAge} years.");

/// <summary>
/// Thrown when an application is submitted without a primary guardian contact.
/// </summary>
public sealed class MissingPrimaryGuardianException()
    : DomainException(
        "An application cannot be submitted without at least one primary guardian contact.");

/// <summary>
/// Thrown when a state transition is attempted out of the required sequential order.
/// E.g. trying to Approve an application that is still in Draft status.
/// </summary>
public sealed class InvalidStateTransitionException(
    string aggregateId,
    string currentStatus,
    string attemptedTransition)
    : DomainException(
        $"Application '{aggregateId}' cannot transition via '{attemptedTransition}' " +
        $"while in '{currentStatus}' status.");

/// <summary>
/// Thrown when any mutation is attempted on an application that has already reached
/// a terminal state (Approved or Rejected).
/// </summary>
public sealed class ApplicationFinalizedException(string aggregateId, string terminalStatus)
    : DomainException(
        $"Application '{aggregateId}' is already in the terminal '{terminalStatus}' state " +
        "and cannot be modified further.");
