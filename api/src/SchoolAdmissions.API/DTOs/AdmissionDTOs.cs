using System.ComponentModel.DataAnnotations;

namespace SchoolAdmissions.API.DTOs;

// ─────────────────────────────────────────────────────────────────────────────
// Request DTOs — received from HTTP clients and mapped to Commands.
// Response DTOs — returned from the API with clean, versioned shapes.
// Using C# records for immutability; Data Annotations for model validation.
// ─────────────────────────────────────────────────────────────────────────────

// ── Start Admission ──────────────────────────────────────────────────────────

/// <summary>Request to start a new admission for a student.</summary>
/// <param name="KidFullName">Full name of the student (2-100 characters). Example: "James William Cooper"</param>
/// <param name="DateOfBirth">Date of birth of the student. Example: "2016-08-15T00:00:00Z"</param>
/// <param name="Grade">Grade level or class (1-20 characters, e.g., "8", "10", "Pre-K"). Example: "8"</param>
/// <param name="AcademicYear">Academic year in YYYY-YYYY format. Example: "2024-2025"</param>
/// <example>
/// {
///     "kidFullName": "James William Cooper",
///     "dateOfBirth": "2016-08-15T00:00:00Z",
///     "grade": "8",
///     "academicYear": "2024-2025"
/// }
/// </example>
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

/// <summary>Request to add a guardian to an admission.</summary>
/// <param name="FullName">Full name of the guardian (2-100 characters). Example: "Jane Marie Johnson"</param>
/// <param name="Relationship">Relationship to the student (max 50 characters). Example: "Mother"</param>
/// <param name="PhoneNumber">Phone number in international format. Example: "+1-555-123-4567"</param>
/// <param name="Email">Email address of the guardian. Example: "jane.johnson@example.com"</param>
/// <param name="IsPrimary">Indicates if this is the primary guardian contact. Example: true</param>
/// <example>
/// {
///     "fullName": "Jane Marie Johnson",
///     "relationship": "Mother",
///     "phoneNumber": "+1-555-123-4567",
///     "email": "jane.johnson@example.com",
///     "isPrimary": true
/// }
/// </example>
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

/// <summary>Response after adding a guardian to an admission.</summary>
/// <remarks>
/// Contains the admission reference and details of the added guardian.
/// 
/// Example JSON response:
/// {
///     "admissionId": "ADM-2024-0001",
///     "guardianFullName": "John Michael Doe",
///     "isPrimary": true,
///     "message": "Guardian added successfully"
/// }
/// </remarks>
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

/// <summary>Request to start the review process for an admission.</summary>
/// <param name="OfficerId">Unique identifier of the admissions officer (2+ characters). Example: "ADO-2024-001"</param>
/// <example>
/// {
///     "officerId": "ADO-2024-001"
/// }
/// </example>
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

/// <summary>Request to approve an admission.</summary>
/// <param name="OfficerId">Unique identifier of the approving officer (2+ characters). Example: "ADO-2024-001"</param>
/// <param name="Remarks">Optional remarks or notes from the officer (max 500 characters). Example: "All documents verified. Student meets all admission criteria."</param>
/// <example>
/// {
///     "officerId": "ADO-2024-001",
///     "remarks": "All documents verified. Student meets all admission criteria."
/// }
/// </example>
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

/// <summary>Request to reject an admission with reason.</summary>
/// <param name="OfficerId">Unique identifier of the rejecting officer (2+ characters). Example: "ADO-2024-001"</param>
/// <param name="RejectionReason">Reason for rejection (5-1000 characters). Example: "Student does not meet the minimum academic requirements for the requested grade level."</param>
/// <example>
/// {
///     "officerId": "ADO-2024-001",
///     "rejectionReason": "Student does not meet the minimum academic requirements for the requested grade level."
/// }
/// </example>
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
