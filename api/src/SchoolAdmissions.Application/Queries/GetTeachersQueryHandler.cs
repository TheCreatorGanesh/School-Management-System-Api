using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EventFlow.PostgreSql.Connections;
using EventFlow.Queries;
using SchoolAdmissions.Application.ReadModels;
using SchoolAdmissions.Core.DTOs;

namespace SchoolAdmissions.Application.Queries;

public sealed class GetTeachersQueryHandler
    : IQueryHandler<GetTeachersQuery, TeacherRegistryResponse>
{
    private readonly IPostgreSqlConnection _connection;

    public GetTeachersQueryHandler(IPostgreSqlConnection connection)
    {
        _connection = connection;
    }

    public async Task<TeacherRegistryResponse> ExecuteQueryAsync(
        GetTeachersQuery query,
        CancellationToken cancellationToken)
    {
        var page = query.Page <= 0 ? 1 : query.Page;
        var limit = query.Limit <= 0 ? 8 : query.Limit;
        var offset = (page - 1) * limit;

        // Map status filter to database options
        var statuses = new List<string>();
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (query.Status.Equals("On Leave", StringComparison.OrdinalIgnoreCase) || 
                query.Status.Equals("Leave", StringComparison.OrdinalIgnoreCase))
            {
                statuses.Add("Leave");
                statuses.Add("On Leave");
            }
            else
            {
                statuses.Add(query.Status);
            }
        }
        var hasStatus = statuses.Count > 0;

        string? deptPattern = null;
        if (!string.IsNullOrWhiteSpace(query.Department))
        {
            if (query.Department.Equals("Mathematics", StringComparison.OrdinalIgnoreCase))
            {
                deptPattern = "%math%";
            }
            else if (query.Department.Equals("Science", StringComparison.OrdinalIgnoreCase))
            {
                deptPattern = "%science%";
            }
            else if (query.Department.Equals("Humanities", StringComparison.OrdinalIgnoreCase))
            {
                deptPattern = "%human%";
            }
            else
            {
                deptPattern = $"%{query.Department.Trim().ToLowerInvariant()}%";
            }
        }

        string? searchPattern = null;
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            searchPattern = $"%{query.Search.Trim().ToLowerInvariant()}%";
        }

        var parameters = new
        {
            Statuses = statuses.ToArray(),
            HasStatus = hasStatus,
            DeptPattern = deptPattern,
            Search = searchPattern,
            Limit = limit,
            Offset = offset
        };

        // Query total count matching filters
        var countRows = await _connection.QueryAsync<int>(
            default,
            cancellationToken,
            """
            SELECT COUNT(*)::int FROM staff
            WHERE (@HasStatus = FALSE OR status = ANY(@Statuses))
              AND (@DeptPattern IS NULL OR LOWER(admindept) LIKE @DeptPattern OR LOWER(adminrole) LIKE @DeptPattern)
              AND (@Search IS NULL OR LOWER(adminname) LIKE @Search OR LOWER(adminemail) LIKE @Search OR LOWER(employeeid) LIKE @Search OR LOWER(adminrole) LIKE @Search OR LOWER(admindept) LIKE @Search)
            """,
            parameters);

        var totalTeachers = countRows.FirstOrDefault();

        // Query rows for current page
        var rows = await _connection.QueryAsync<StaffReadModel>(
            default,
            cancellationToken,
            """
            SELECT * FROM staff
            WHERE (@HasStatus = FALSE OR status = ANY(@Statuses))
              AND (@DeptPattern IS NULL OR LOWER(admindept) LIKE @DeptPattern OR LOWER(adminrole) LIKE @DeptPattern)
              AND (@Search IS NULL OR LOWER(adminname) LIKE @Search OR LOWER(adminemail) LIKE @Search OR LOWER(employeeid) LIKE @Search OR LOWER(adminrole) LIKE @Search OR LOWER(admindept) LIKE @Search)
            ORDER BY onboardedat DESC, employeeid ASC
            LIMIT @Limit OFFSET @Offset
            """,
            parameters);

        var teacherRecords = rows.Select(t =>
        {
            var qualification = DetermineQualification(
                t.AdminName, 
                t.AdminRole, 
                t.AdminDept, 
                t.ProfessionalBio ?? string.Empty);

            // Normalize "Leave" status string to display "On Leave" in UI
            var statusDisplay = t.Status;
            if (t.Status.Equals("Leave", StringComparison.OrdinalIgnoreCase))
            {
                statusDisplay = "On Leave";
            }

            return new TeacherRecord
            {
                EmployeeId = t.EmployeeId,
                Name = t.AdminName,
                Email = t.AdminEmail,
                Contact = t.AdminPhone,
                Qualification = qualification,
                Department = t.AdminDept.Contains("Office") ? t.AdminDept.Split("Office")[0].Trim() : t.AdminDept,
                Status = statusDisplay,
                PhotoUrl = t.PhotoUrl,
                Username = t.Username
            };
        }).ToList();

        var totalPages = totalTeachers == 0 ? 0 : (int)Math.Ceiling((double)totalTeachers / limit);

        return new TeacherRegistryResponse
        {
            Teachers = teacherRecords,
            TotalTeachers = totalTeachers,
            Page = page,
            PageSize = limit,
            TotalPages = totalPages
        };
    }

    private static string DetermineQualification(string name, string role, string dept, string bio)
    {
        var lowerName = name.ToLowerInvariant();
        var lowerRole = role.ToLowerInvariant();
        var lowerDept = dept.ToLowerInvariant();
        var lowerBio = bio.ToLowerInvariant();

        string degree = "B.Ed.";
        if (lowerName.Contains("dr.") || lowerName.StartsWith("dr ") || lowerBio.Contains("ph.d") || lowerBio.Contains("phd") || lowerBio.Contains("doctorate"))
        {
            degree = "Ph.D.";
        }
        else if (lowerRole.Contains("senior") || lowerRole.Contains("lead") || lowerBio.Contains("master") || lowerBio.Contains("m.sc") || lowerBio.Contains("m.a") || lowerBio.Contains("msc") || lowerBio.Contains("ma"))
        {
            degree = (lowerRole.Contains("english") || lowerRole.Contains("literature") || lowerRole.Contains("history") || lowerDept.Contains("humanities")) ? "M.A." : "M.Sc.";
        }

        string subject = "Education";
        if (lowerRole.Contains("math") || lowerRole.Contains("calculus") || lowerDept.Contains("math"))
        {
            subject = "Mathematics";
        }
        else if (lowerRole.Contains("physics") || lowerDept.Contains("physics"))
        {
            subject = "Physics";
        }
        else if (lowerRole.Contains("chemistry") || lowerRole.Contains("biology") || lowerRole.Contains("science") || lowerDept.Contains("science"))
        {
            subject = "Science";
        }
        else if (lowerRole.Contains("english") || lowerRole.Contains("literature") || lowerDept.Contains("humanities") || lowerRole.Contains("history"))
        {
            subject = "English Lit";
        }
        else if (lowerRole.Contains("physical") || lowerRole.Contains("pe") || lowerRole.Contains("gym") || lowerDept.Contains("sports"))
        {
            subject = "Physical Ed";
        }

        return $"{degree} {subject}";
    }
}
