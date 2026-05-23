using System.ComponentModel.DataAnnotations;

namespace SchoolAdmissions.API.DTOs;

// ─────────────────────────────────────────────────────────────────────────────
// Request DTOs — received from HTTP clients and mapped to Commands.
// Response DTOs — returned from the API with clean, versioned shapes.
// Using C# records for immutability; Data Annotations for model validation.
// ─────────────────────────────────────────────────────────────────────────────

// ── Start Admission ──────────────────────────────────────────────────────────

public sealed record StartAdmissionRequest(
    [Required, MinLength(2), MaxLength(100)]
    string KidFullName,

    [Required]
    DateTime DateOfBirth,

    [Required, MinLength(1), MaxLength(20)]
    string Grade,

    [Required, RegularExpression(@"^\d{4}-\d{4}$",
        ErrorMessage = "Academic year must follow the pattern YYYY-YYYY, e.g. 2024-2025.")]
    string AcademicYear
);

public sealed record StartAdmissionResponse(
    string AdmissionId,
    string KidFullName,
    string Status,
    DateTimeOffset StartedAt
);

// ── Add Guardian ─────────────────────────────────────────────────────────────

public sealed record AddGuardianRequest(
    [Required, MinLength(2), MaxLength(100)]
    string FullName,

    [Required, MaxLength(50)]
    string Relationship,

    [Required, Phone]
    string PhoneNumber,

    [Required, EmailAddress]
    string Email,

    bool IsPrimary
);

public sealed record AddGuardianResponse(
    string AdmissionId,
    string GuardianFullName,
    bool IsPrimary,
    string Message
);

// ── Submit Application ────────────────────────────────────────────────────────

public sealed record SubmitAdmissionResponse(
    string AdmissionId,
    string Status,
    DateTimeOffset SubmittedAt,
    string Message
);

// ── Start Review ──────────────────────────────────────────────────────────────

public sealed record StartReviewRequest(
    [Required, MinLength(2)]
    string OfficerId
);

public sealed record StartReviewResponse(
    string AdmissionId,
    string Status,
    string OfficerId,
    string Message
);

// ── Approve ───────────────────────────────────────────────────────────────────

public sealed record ApproveAdmissionRequest(
    [Required, MinLength(2)]
    string OfficerId,

    [MaxLength(500)]
    string? Remarks
);

public sealed record DecisionResponse(
    string AdmissionId,
    string Status,
    string OfficerId,
    string? Remarks,
    DateTimeOffset DecidedAt,
    string Message
);

// ── Reject ────────────────────────────────────────────────────────────────────

public sealed record RejectAdmissionRequest(
    [Required, MinLength(2)]
    string OfficerId,

    [Required, MinLength(5), MaxLength(1000)]
    string RejectionReason
);

// ── Health Check ──────────────────────────────────────────────────────────────

public sealed record HealthCheckDependencies(
    string Database,
    string EventFlow
);

public sealed record HealthCheckResponse(
    string Status,
    string Service,
    string Version,
    string Framework,
    DateTimeOffset Timestamp,
    HealthCheckDependencies Dependencies,
    string? Reason = null
);

// ── Error ─────────────────────────────────────────────────────────────────────

public sealed record ErrorResponse(
    string Error,
    string Detail,
    string TraceId
);
