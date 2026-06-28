namespace SchoolAdmissions.Core.DTOs;

public sealed class DashboardSearchResult
{
    public required List<SearchStudentItem> Students { get; set; } = [];
    public required List<SearchTeacherItem> Teachers { get; set; } = [];
    public required List<AssignedClass> Classes { get; set; } = [];
}

public sealed class SearchStudentItem
{
    public required string StudentId { get; set; }
    public required string StudentName { get; set; }
    public required string Grade { get; set; }
}

public sealed class SearchTeacherItem
{
    public required string EmployeeId { get; set; }
    public required string TeacherName { get; set; }
    public required string Department { get; set; }
}
