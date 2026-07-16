using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EventFlow.PostgreSql.Connections;
using EventFlow.Queries;
using SchoolAdmissions.Application.ReadModels;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Core.Utilities;

namespace SchoolAdmissions.Application.Queries;

public sealed class GetStudentsQueryHandler
    : IQueryHandler<GetStudentsQuery, StudentRegistryResponse>
{
    private readonly IPostgreSqlConnection _connection;

    public GetStudentsQueryHandler(IPostgreSqlConnection connection)
    {
        _connection = connection;
    }

    public async Task<StudentRegistryResponse> ExecuteQueryAsync(
        GetStudentsQuery query,
        CancellationToken cancellationToken)
    {
        var page = query.Page <= 0 ? 1 : query.Page;
        var limit = query.Limit <= 0 ? 8 : query.Limit;
        var offset = (page - 1) * limit;

        // Map request status to database statuses
        var statuses = new List<string>();
        if (string.IsNullOrWhiteSpace(query.Status))
        {
            statuses.Add("Approved");
            statuses.Add("Submitted");
            statuses.Add("UnderReview");
        }
        else if (query.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))
        {
            statuses.Add("Approved");
        }
        else if (query.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase))
        {
            statuses.Add("Submitted");
            statuses.Add("UnderReview");
        }
        else if (query.Status.Equals("On Leave", StringComparison.OrdinalIgnoreCase))
        {
            statuses.Add("On Leave");
        }
        else if (query.Status.Equals("Graduated", StringComparison.OrdinalIgnoreCase))
        {
            statuses.Add("Graduated");
        }
        else
        {
            statuses.Add(query.Status);
        }

        string? searchPattern = null;
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            searchPattern = $"%{query.Search.Trim().ToLowerInvariant()}%";
        }

        var parameters = new
        {
            Statuses = statuses.ToArray(),
            Search = searchPattern,
            Limit = limit,
            Offset = offset
        };

        // Query total count matching the filters
                var countRows = await _connection.QueryAsync<int>(
                        default,
                        cancellationToken,
                        """
                        SELECT COUNT(*)::int FROM admission
                        WHERE status = ANY(@Statuses)
                            AND (@Search IS NULL OR LOWER(kidfullname) LIKE @Search OR LOWER(admissionid) LIKE @Search)
                        """,
                        parameters);

        var totalStudents = countRows.FirstOrDefault();

        // Query rows for the current page
                var rows = await _connection.QueryAsync<AdmissionReadModel>(
                        default,
                        cancellationToken,
                        """
                        SELECT * FROM admission
                        WHERE status = ANY(@Statuses)
                            AND (@Search IS NULL OR LOWER(kidfullname) LIKE @Search OR LOWER(admissionid) LIKE @Search)
                        ORDER BY startedat DESC
                        LIMIT @Limit OFFSET @Offset
                        """,
                        parameters);

        var studentRecords = rows.Select(s =>
        {
            // Deterministic stable student ID based on Guid hash
            var guid = IdentityGuidParser.ParseGuid(s.AdmissionId);
            var hash = Math.Abs(guid.GetHashCode()) % 9000 + 1000;
            var year = s.StartedAt.Year;
            var studentId = $"STU-{year}-{hash}";

            // Map database status to registry status
            var registryStatus = s.Status switch
            {
                "Approved" => "Active",
                "Submitted" => "Pending",
                "UnderReview" => "Pending",
                _ => s.Status
            };

            // Grade Class (e.g. Grade 11-B) deterministically assigned section based on name hash
            var section = (char)('A' + (Math.Abs(s.KidFullName.GetHashCode()) % 4));
            var gradeClass = $"Grade {s.Grade}-{section}";

            // Enrollment date formatted display
            var enrollmentDate = s.DecidedAt?.ToString("MMM dd, yyyy")
                                 ?? s.SubmittedAt?.ToString("MMM dd, yyyy")
                                 ?? s.StartedAt.ToString("MMM dd, yyyy");

            return new StudentRecord
            {
                Name = s.KidFullName,
                StudentId = studentId,
                GradeClass = gradeClass,
                EnrollmentDate = enrollmentDate,
                Status = registryStatus
            };
        }).ToList();

        var totalPages = totalStudents == 0 ? 0 : (int)Math.Ceiling((double)totalStudents / limit);

        return new StudentRegistryResponse
        {
            Students = studentRecords,
            TotalStudents = totalStudents,
            Page = page,
            PageSize = limit,
            TotalPages = totalPages
        };
    }
}
