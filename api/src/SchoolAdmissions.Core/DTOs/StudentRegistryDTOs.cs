using System;
using System.Collections.Generic;

namespace SchoolAdmissions.Core.DTOs;

/// <summary>
/// Data transfer object representing the paginated list of students and pagination metadata.
/// </summary>
public sealed class StudentRegistryResponse
{
    /// <summary>
    /// The list of student records on the current page.
    /// </summary>
    public required List<StudentRecord> Students { get; set; } = [];

    /// <summary>
    /// Total number of student records matching query filters.
    /// </summary>
    /// <example>152</example>
    public required int TotalStudents { get; set; }

    /// <summary>
    /// Current page number.
    /// </summary>
    /// <example>1</example>
    public required int Page { get; set; }

    /// <summary>
    /// Number of records per page.
    /// </summary>
    /// <example>8</example>
    public required int PageSize { get; set; }

    /// <summary>
    /// Total number of pages.
    /// </summary>
    /// <example>19</example>
    public required int TotalPages { get; set; }
}

/// <summary>
/// Data transfer object representing details of a single student in the registry.
/// </summary>
public sealed class StudentRecord
{
    /// <summary>
    /// Full name of the student.
    /// </summary>
    /// <example>Alex Johnson</example>
    public required string Name { get; set; }

    /// <summary>
    /// Unique official student identification code.
    /// </summary>
    /// <example>STU-2024-0412</example>
    public required string StudentId { get; set; }

    /// <summary>
    /// Grade level and class division.
    /// </summary>
    /// <example>Grade 11-B</example>
    public required string GradeClass { get; set; }

    /// <summary>
    /// The date when student was enrolled (user-friendly display format).
    /// </summary>
    /// <example>Aug 15, 2024</example>
    public required string EnrollmentDate { get; set; }

    /// <summary>
    /// Current enrollment status of the student.
    /// </summary>
    /// <example>Active</example>
    public required string Status { get; set; }
}

/// <summary>
/// Detailed student information.
/// </summary>
public sealed class StudentDetails
{
    public required string Name { get; set; }
    public required string StudentId { get; set; }
    public string? ProfileImage { get; set; }
    public required string Status { get; set; }
    public required string JoinDate { get; set; }
    public required PersonalInformation PersonalInformation { get; set; }
    public required AcademicStanding AcademicStanding { get; set; }
    public required ParentalContact ParentalContact { get; set; }
    public required List<EnrollmentHistoryEntry> EnrollmentHistory { get; set; } = [];
}

/// <summary>
/// Student's personal information.
/// </summary>
public sealed class PersonalInformation
{
    public required DateTime DateOfBirth { get; set; }
    public required string Gender { get; set; }
    public required string Address { get; set; }
    public string? MedicalNotes { get; set; }
}

/// <summary>
/// Student's academic standing.
/// </summary>
public sealed class AcademicStanding
{
    public required string CurrentGrade { get; set; }
    public required string AcademicYear { get; set; }
    public required List<SubjectPerformance> SubjectPerformance { get; set; } = [];
}

/// <summary>
/// Subject performance details.
/// </summary>
public sealed class SubjectPerformance
{
    public required string Subject { get; set; }
    public required float Percentage { get; set; }
}

/// <summary>
/// Parental contact details.
/// </summary>
public sealed class ParentalContact
{
    public required string GuardianName { get; set; }
    public required string Relationship { get; set; }
    public required string PhoneNumber { get; set; }
    public required string Email { get; set; }
    public string? ProfileImage { get; set; }
}

/// <summary>
/// Entry in the student's enrollment history.
/// </summary>
public sealed class EnrollmentHistoryEntry
{
    public required string Grade { get; set; }
    public required string DateRange { get; set; }
    public required string Status { get; set; }
    public string? Notes { get; set; }
}
