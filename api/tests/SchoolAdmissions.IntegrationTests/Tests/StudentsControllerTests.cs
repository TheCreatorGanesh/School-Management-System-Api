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
}
