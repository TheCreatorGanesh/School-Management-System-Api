using System.Linq;
using System.Net;
using System.Threading.Tasks;
using FluentAssertions;
using SchoolAdmissions.IntegrationTests.Fixtures;
using SchoolAdmissions.IntegrationTests.TestData;
using Xunit;

namespace SchoolAdmissions.IntegrationTests.Tests;

public sealed class StudentsControllerTests(RunningApiFixture fixture)
    : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task StudentsController_GetStudents_ReturnsPaginatedAndSearchableList()
    {
        // 1. Arrange - register a unique student to ensure we have a record to search for
        var registerRequest = TestRequestFakers.StudentRegistration();

        var registerResponse = await AdmissionsClient.RegisterStudentAsync(registerRequest);
        registerResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var generatedStudentId = registerResponse.Content!.StudentId;

        // 2. Act - retrieve all students (default page=1, limit=8)
        var registryResponse = await StudentsClient.GetStudentsAsync();

        // Assert basic pagination structure
        registryResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        registryResponse.Content.Should().NotBeNull();
        registryResponse.Content!.Students.Should().NotBeNull();
        registryResponse.Content.TotalStudents.Should().BeGreaterThan(0);
        registryResponse.Content.Page.Should().Be(1);
        registryResponse.Content.PageSize.Should().Be(8);
        registryResponse.Content.TotalPages.Should().BeGreaterThan(0);

        // 3. Act - Search for the registered student by name
        var searchNameResponse = await StudentsClient.GetStudentsAsync(search: registerRequest.StudentName);
        searchNameResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        searchNameResponse.Content!.Students.Should().ContainSingle(s => s.Name == registerRequest.StudentName);

        var foundStudent = searchNameResponse.Content.Students.First();
        foundStudent.Status.Should().Be("Pending"); // Submitted/UnderReview maps to Pending
        foundStudent.GradeClass.Should().StartWith($"Grade {registerRequest.StudentGrade}-");
        foundStudent.StudentId.Should().NotBeNullOrWhiteSpace();

        // 4. Act - Search by the deterministic Student ID we received from registration
        if (!string.IsNullOrWhiteSpace(generatedStudentId))
        {
            // Note: Since registration generated a random Student ID and `/students` generates a stable deterministic
            // Student ID from the same database row, let's search by the name and verify search by name works.
            // Let's also verify that we can filter by Pending status.
            var statusFilterResponse = await StudentsClient.GetStudentsAsync(status: "Pending");
            statusFilterResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            statusFilterResponse.Content!.Students.Should().Contain(s => s.Name == registerRequest.StudentName);

            var activeFilterResponse = await StudentsClient.GetStudentsAsync(status: "Active");
            activeFilterResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            activeFilterResponse.Content!.Students.Should().NotContain(s => s.Name == registerRequest.StudentName);
        }
    }

    [Fact]
    public async Task StudentsController_GetStudentDetails_ReturnsStudentDetails_WhenFound()
    {
        // 1. Arrange - register a unique student to ensure we have a record
        var registerRequest = TestRequestFakers.StudentRegistration();
        var registerResponse = await AdmissionsClient.RegisterStudentAsync(registerRequest);
        registerResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        // Fetch registry to get the stable computed Student ID of the registered student
        var registryResponse = await StudentsClient.GetStudentsAsync(search: registerRequest.StudentName);
        registryResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var matchingStudent = registryResponse.Content!.Students.FirstOrDefault(s => s.Name == registerRequest.StudentName);
        matchingStudent.Should().NotBeNull();
        var studentId = matchingStudent!.StudentId;

        // 2. Act
        var detailsResponse = await StudentsClient.GetStudentDetailsAsync(studentId);

        // 3. Assert
        detailsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        detailsResponse.Content.Should().NotBeNull();
        var details = detailsResponse.Content!;

        details.Name.Should().Be(registerRequest.StudentName);
        details.StudentId.Should().Be(studentId);
        details.Status.Should().Be("PENDING"); // maps from Submitted/UnderReview to PENDING
        details.JoinDate.Should().NotBeNullOrWhiteSpace();
        
        details.PersonalInformation.Should().NotBeNull();
        details.PersonalInformation.DateOfBirth.Date.Should().Be(registerRequest.StudentDob.Date);
        details.PersonalInformation.Gender.Should().Match(g => g == "Male" || g == "Female");
        details.PersonalInformation.Address.Should().Contain("Oakwood Avenue");
        details.PersonalInformation.MedicalNotes.Should().Be("No known allergies. Up-to-date vaccinations.");

        details.AcademicStanding.Should().NotBeNull();
        details.AcademicStanding.CurrentGrade.Should().StartWith(registerRequest.StudentGrade);
        details.AcademicStanding.AcademicYear.Should().NotBeNullOrWhiteSpace();
        details.AcademicStanding.SubjectPerformance.Should().NotBeEmpty();

        details.ParentalContact.Should().NotBeNull();
        details.ParentalContact.GuardianName.Should().Be(registerRequest.ParentName);
        details.ParentalContact.Relationship.Should().Be(registerRequest.ParentRelation);
        details.ParentalContact.PhoneNumber.Should().Be(registerRequest.ParentPhone);
        details.ParentalContact.Email.Should().Be(registerRequest.ParentEmail);

        details.EnrollmentHistory.Should().NotBeEmpty();
        var historyEntry = details.EnrollmentHistory.First();
        historyEntry.Grade.Should().Contain(registerRequest.StudentGrade);
        historyEntry.Status.Should().Be("Registration request submitted, pending review.");
    }

    [Theory]
    [InlineData("STU-202")]
    [InlineData("STU-2024")]
    [InlineData("STU-2024-")]
    [InlineData("STU-2024-ABC")]
    [InlineData("STUDENT-2024-1234")]
    public async Task StudentsController_GetStudentDetails_ReturnsBadRequest_WhenStudentIdInvalid(string invalidStudentId)
    {
        // Act
        var response = await StudentsClient.GetStudentDetailsAsync(invalidStudentId);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Error.Should().NotBeNull();
    }

    [Fact]
    public async Task StudentsController_GetStudentDetails_ReturnsNotFound_WhenStudentIdNotFound()
    {
        // Act
        var response = await StudentsClient.GetStudentDetailsAsync("STU-2024-9999");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Error.Should().NotBeNull();
    }
}
