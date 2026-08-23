using Bogus;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Core.DTOs.Admission;

namespace SchoolAdmissions.IntegrationTests.TestData;

internal static class TestRequestFakers
{
    private static readonly string[] StudentGenders = ["Male", "Female", "Non-Binary"];
    private static readonly string[] GuardianRelations = ["Mother", "Father", "Guardian"];
    private static readonly string[] Departments = ["Mathematics", "Science", "Humanities", "Student Support"];
    private static readonly string[] TeacherRoles = ["Mathematics Teacher", "Science Teacher", "English Teacher", "Guidance Counselor"];
    private static readonly string[] ScheduleDays = ["MWF", "TTh", "Mon, Wed, Fri", "Tue, Thu"];

    public static StudentRegistrationRequest StudentRegistration()
    {
        return new Faker<StudentRegistrationRequest>()
            .RuleFor(r => r.StudentName, f => $"{f.Name.FirstName()} {f.Name.LastName()}")
            .RuleFor(r => r.StudentDob, f => DateTime.UtcNow.AddYears(-f.Random.Int(5, 17)).AddDays(-f.Random.Int(0, 364)))
            .RuleFor(r => r.StudentGender, f => f.PickRandom(StudentGenders))
            .RuleFor(r => r.StudentGrade, f => f.Random.Int(1, 12).ToString())
            .RuleFor(r => r.ParentName, f => f.Name.FullName())
            .RuleFor(r => r.ParentRelation, f => f.PickRandom(GuardianRelations))
            .RuleFor(r => r.ParentPhone, f => f.Phone.PhoneNumber("+1 (###) ###-####"))
            .RuleFor(r => r.ParentEmail, f => f.Internet.Email(provider: "example.com").ToLowerInvariant())
            .RuleFor(r => r.PrevSchool, f => $"{f.Address.City()} {f.PickRandom("Elementary", "Middle", "High")} School")
            .RuleFor(r => r.PrevGpa, f => (float)Math.Round(f.Random.Float(2.0f, 4.0f), 2))
            .RuleFor(r => r.PrevYear, f => $"{DateTime.UtcNow.Year - 1}-{DateTime.UtcNow.Year}")
            .Generate();
    }

    public static FacultyOnboardingRequest FacultyOnboarding()
    {
        return new Faker<FacultyOnboardingRequest>()
            .CustomInstantiator(f =>
            {
                var firstName = f.Name.FirstName();
                var lastName = f.Name.LastName();
                var uniqueSuffix = f.Random.Guid().ToString("N")[..12];
                var displayName = $"Professor {firstName} {lastName} {uniqueSuffix}";

                return new FacultyOnboardingRequest
                {
                    TeacherName = displayName,
                    TeacherEmail = f.Internet.Email(firstName, lastName, "academic-high.edu").ToLowerInvariant(),
                    TeacherRole = f.PickRandom(TeacherRoles),
                    TeacherDept = f.PickRandom(Departments),
                    ContactNumber = f.Phone.PhoneNumber("+1 (###) ###-####"),
                    ProfessionalBio = f.Lorem.Sentence(),
                    PhotoUrl = f.Internet.Avatar()
                };
            })
            .Generate();
    }

    public static ProfileUpdateRequest ProfileUpdate()
    {
        return new Faker<ProfileUpdateRequest>()
            .RuleFor(r => r.AdminName, f => $"Dr. {f.Name.FullName()}")
            .RuleFor(r => r.AdminEmail, f => f.Internet.Email(provider: "academic-high.edu").ToLowerInvariant())
            .RuleFor(r => r.AdminPhone, f => f.Phone.PhoneNumber("+1 (###) ###-####"))
            .RuleFor(r => r.AdminDept, f => $"{f.PickRandom(Departments)} Office {f.Address.BuildingNumber()}")
            .RuleFor(r => r.AdminRole, f => f.PickRandom("Department Lead", "Admissions Officer", "Academic Coordinator"))
            .Generate();
    }

    public static RequestClassAssignmentRequest ClassAssignment()
    {
        return new Faker<RequestClassAssignmentRequest>()
            .RuleFor(r => r.ClassName, f => $"{f.PickRandom("Algebra", "Biology", "Literature", "History")} {f.Random.Int(100, 499)}")
            .RuleFor(r => r.Room, f => $"Room {f.Random.Int(100, 499)}")
            .RuleFor(r => r.ScheduleDays, f => f.PickRandom(ScheduleDays))
            .RuleFor(r => r.ScheduleTime, f =>
            {
                var hour = f.Random.Int(8, 15);
                var start = DateTime.Today.AddHours(hour);
                var end = start.AddMinutes(f.PickRandom(45, 60, 90));

                return $"{start:hh:mm tt} - {end:hh:mm tt}";
            })
            .Generate();
    }

    public static LoginRequest SeededStaffLogin()
    {
        return new Faker<LoginRequest>()
            .RuleFor(r => r.StaffId, "erodriguez_staff")
            .RuleFor(r => r.Password, "securePassword123")
            .Generate();
    }

    public static LoginRequest InvalidLogin()
    {
        return new Faker<LoginRequest>()
            .RuleFor(r => r.StaffId, f => f.Internet.UserName())
            .RuleFor(r => r.Password, f => f.Internet.Password())
            .Generate();
    }
}
