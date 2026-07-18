using EventFlow.Queries;
using SchoolAdmissions.Core.DTOs;

namespace SchoolAdmissions.Application.Queries;

/// <summary>
/// Query for retrieving detailed student information by studentId.
/// </summary>
public sealed class GetStudentDetailsQuery(string studentId) : IQuery<StudentDetails?>
{
    public string StudentId { get; } = studentId;
}
