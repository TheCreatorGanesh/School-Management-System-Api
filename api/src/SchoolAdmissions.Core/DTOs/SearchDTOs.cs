namespace SchoolAdmissions.Core.DTOs;

/// <summary>
/// Data transfer object representing the search results for the dashboard.
/// </summary>
public sealed class DashboardSearchResult
{
    /// <summary>
    /// The list of students matching the search query.
    /// </summary>
    public required List<SearchStudentItem> Students { get; set; } = [];

    /// <summary>
    /// The list of teachers matching the search query.
    /// </summary>
    public required List<SearchTeacherItem> Teachers { get; set; } = [];

    /// <summary>
    /// The list of classes matching the search query.
    /// </summary>
    public required List<AssignedClass> Classes { get; set; } = [];
}

/// <summary>
/// Brief search result details for a student.
/// </summary>
public sealed class SearchStudentItem
{
    /// <summary>
    /// The unique student ID.
    /// </summary>
    /// <example>STU-2026-4839</example>
    public required string StudentId { get; set; }

    /// <summary>
    /// The full name of the student.
    /// </summary>
    /// <example>James William Cooper</example>
    public required string StudentName { get; set; }

    /// <summary>
    /// The grade level of the student.
    /// </summary>
    /// <example>8</example>
    public required string Grade { get; set; }
}

/// <summary>
/// Brief search result details for a teacher.
/// </summary>
public sealed class SearchTeacherItem
{
    /// <summary>
    /// The unique employee ID of the teacher.
    /// </summary>
    /// <example>EDU-2024-0082</example>
    public required string EmployeeId { get; set; }

    /// <summary>
    /// The full name of the teacher.
    /// </summary>
    /// <example>Dr. Elena Rodriguez</example>
    public required string TeacherName { get; set; }

    /// <summary>
    /// The department name the teacher belongs to.
    /// </summary>
    /// <example>Admissions &amp; Enrollment</example>
    public required string Department { get; set; }
}
