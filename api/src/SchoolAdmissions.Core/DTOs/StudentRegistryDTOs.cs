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
