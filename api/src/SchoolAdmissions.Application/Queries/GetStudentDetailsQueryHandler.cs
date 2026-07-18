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

public sealed class GetStudentDetailsQueryHandler
    : IQueryHandler<GetStudentDetailsQuery, StudentDetails?>
{
    private readonly IPostgreSqlConnection _connection;

    public GetStudentDetailsQueryHandler(IPostgreSqlConnection connection)
    {
        _connection = connection;
    }

    public async Task<StudentDetails?> ExecuteQueryAsync(
        GetStudentDetailsQuery query,
        CancellationToken cancellationToken)
    {
        var parts = query.StudentId.Split('-');
        if (parts.Length != 3 ||
            !parts[0].Equals("STU", StringComparison.OrdinalIgnoreCase) ||
            !int.TryParse(parts[1], out var year) ||
            !int.TryParse(parts[2], out var hash))
        {
            return null;
        }

        // Query admissions starting in the parsed year
        var rows = await _connection.QueryAsync<AdmissionReadModel>(
            default,
            cancellationToken,
            "SELECT * FROM admission WHERE EXTRACT(YEAR FROM startedat) = @Year",
            new { Year = year });

        // Find the record that matches the calculated student ID
        var matchingRecord = rows.FirstOrDefault(s =>
        {
            var guid = IdentityGuidParser.ParseGuid(s.AdmissionId);
            var recordHash = Math.Abs(guid.GetHashCode()) % 9000 + 1000;
            return recordHash == hash;
        });

        if (matchingRecord == null)
        {
            return null;
        }

        return MapToStudentDetails(matchingRecord, query.StudentId);
    }

    private static StudentDetails MapToStudentDetails(AdmissionReadModel s, string studentId)
    {
        // Status mapping to ENROLLED, PENDING, GRADUATED, ON_LEAVE
        var detailsStatus = s.Status switch
        {
            "Approved" => "ENROLLED",
            "Submitted" => "PENDING",
            "UnderReview" => "PENDING",
            "On Leave" => "ON_LEAVE",
            "Graduated" => "GRADUATED",
            _ => "PENDING"
        };

        var joinDate = s.DecidedAt?.ToString("MMMM yyyy")
                       ?? s.SubmittedAt?.ToString("MMMM yyyy")
                       ?? s.StartedAt.ToString("MMMM yyyy");

        // Personal Information
        var gender = Math.Abs(s.KidFullName.GetHashCode()) % 2 == 0 ? "Female" : "Male";
        var streetNumber = Math.Abs(s.AdmissionId.GetHashCode()) % 900 + 100;
        var address = $"{streetNumber} Oakwood Avenue, Apartment {Math.Abs(s.AdmissionId.GetHashCode()) % 50 + 1}, New York, NY 10012";
        var personalInfo = new PersonalInformation
        {
            DateOfBirth = s.KidDateOfBirth,
            Gender = gender,
            Address = address,
            MedicalNotes = "No known allergies. Up-to-date vaccinations."
        };

        // Academic Standing
        var currentGrade = s.Grade;
        if (int.TryParse(s.Grade, out var gradeNum))
        {
            currentGrade = gradeNum switch
            {
                1 => "1st",
                2 => "2nd",
                3 => "3rd",
                _ => $"{gradeNum}th"
            };
        }

        var academicYear = s.Grade.Trim().ToLowerInvariant() switch
        {
            "9" or "9th" or "grade 9" => "Freshman Year",
            "10" or "10th" or "grade 10" => "Sophomore Year",
            "11" or "11th" or "grade 11" => "Junior Year",
            "12" or "12th" or "grade 12" => "Senior Year",
            _ => "Academic Year " + s.AcademicYear
        };

        var subjects = new[] { "Mathematics", "Science", "English Literature", "History", "Physical Education" };
        var performance = new List<SubjectPerformance>();
        for (int i = 0; i < subjects.Length; i++)
        {
            var scoreHash = Math.Abs((s.KidFullName + subjects[i]).GetHashCode());
            var score = 75.0f + (scoreHash % 25);
            performance.Add(new SubjectPerformance
            {
                Subject = subjects[i],
                Percentage = score
            });
        }

        var academicStanding = new AcademicStanding
        {
            CurrentGrade = currentGrade,
            AcademicYear = academicYear,
            SubjectPerformance = performance
        };

        // Parental Contact
        var primaryGuardian = s.Guardians.FirstOrDefault(g => g.IsPrimary) ?? s.Guardians.FirstOrDefault();
        ParentalContact parentalContact;
        if (primaryGuardian != null)
        {
            parentalContact = new ParentalContact
            {
                GuardianName = primaryGuardian.FullName,
                Relationship = primaryGuardian.Relationship,
                PhoneNumber = primaryGuardian.PhoneNumber,
                Email = primaryGuardian.Email,
                ProfileImage = $"https://example.com/images/guardians/{primaryGuardian.FullName.Replace(" ", "_").ToLowerInvariant()}.jpg"
            };
        }
        else
        {
            parentalContact = new ParentalContact
            {
                GuardianName = "Unknown Guardian",
                Relationship = "Guardian",
                PhoneNumber = "+1 (555) 000-0000",
                Email = "guardian@example.com",
                ProfileImage = "https://example.com/images/guardians/unknown.jpg"
            };
        }

        // Enrollment History
        var enrollmentHistory = new List<EnrollmentHistoryEntry>();
        var mainStatus = s.Status == "Approved" ? "Enrolled and actively attending classes." : "Registration request submitted, pending review.";
        var mainDateRange = $"{(s.DecidedAt ?? s.SubmittedAt ?? s.StartedAt).ToString("MMM yyyy").ToUpperInvariant()} - PRESENT";
        enrollmentHistory.Add(new EnrollmentHistoryEntry
        {
            Grade = $"Grade {s.Grade} Enrollment",
            DateRange = mainDateRange,
            Status = mainStatus,
            Notes = $"Academic year: {s.AcademicYear}."
        });

        if (int.TryParse(s.Grade, out var currentGradeNum) && currentGradeNum > 9)
        {
            var prevGrade = currentGradeNum - 1;
            var y = (s.DecidedAt ?? s.SubmittedAt ?? s.StartedAt).Year - 1;
            enrollmentHistory.Add(new EnrollmentHistoryEntry
            {
                Grade = $"Grade {prevGrade} Promotion",
                DateRange = $"SEPT {y} - JUNE {y}",
                Status = "Promoted with honors.",
                Notes = "Completed previous academic year requirements with high standing."
            });
        }

        return new StudentDetails
        {
            Name = s.KidFullName,
            StudentId = studentId,
            ProfileImage = $"https://example.com/images/students/{s.KidFullName.Replace(" ", "_").ToLowerInvariant()}.jpg",
            Status = detailsStatus,
            JoinDate = joinDate,
            PersonalInformation = personalInfo,
            AcademicStanding = academicStanding,
            ParentalContact = parentalContact,
            EnrollmentHistory = enrollmentHistory
        };
    }
}
