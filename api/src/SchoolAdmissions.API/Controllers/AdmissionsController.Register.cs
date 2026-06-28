using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Core.DTOs;
using SchoolAdmissions.Core.DTOs.Admission;
using SchoolAdmissions.Core.Exceptions;
using SchoolAdmissions.Core.Identities;
using SchoolAdmissions.Core.ValueObjects;

namespace SchoolAdmissions.API.Controllers;

public sealed partial class AdmissionsController
{
    [Authorize]
    [HttpPost("register")]
    [ProducesResponseType(typeof(StudentRegistrationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RegisterStudent(
        [FromBody] StudentRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        logger.LogInformation("New student registration requested for: {StudentName}", request.StudentName);

        var admissionId = AdmissionId.New;

        try
        {
            // 1. Start application
            var kidDetails = KidDetails.Create(
                request.StudentName,
                request.StudentDob,
                request.StudentGrade);

            var academicYear = request.PrevYear ?? "2026-2027";
            await commandBus.PublishAsync(
                new StartAdmissionCommand(admissionId, kidDetails, academicYear),
                cancellationToken);

            // 2. Add primary guardian
            var guardian = GuardianContact.Create(
                request.ParentName,
                request.ParentRelation,
                request.ParentPhone,
                request.ParentEmail,
                isPrimary: true);

            await commandBus.PublishAsync(
                new AddGuardianCommand(admissionId, guardian),
                cancellationToken);

            // 3. Submit application
            await commandBus.PublishAsync(
                new SubmitAdmissionCommand(admissionId),
                cancellationToken);

            // 4. Generate notification for the admissions officer (Dr. Elena Rodriguez, employee ID: EDU-2024-0082)
            var notificationId = NotificationId.New;
            var notificationMsg = $"{request.StudentName} has submitted a registration request for Grade {request.StudentGrade}.";
            await commandBus.PublishAsync(
                new CreateNotificationCommand(
                    notificationId,
                    employeeId: "EDU-2024-0082",
                    title: "New Student Application",
                    message: notificationMsg,
                    type: "info"
                ),
                cancellationToken);

            var random = new Random();
            var generatedStudentId = $"STU-2026-{random.Next(1000, 9999)}";

            logger.LogInformation("Student registered successfully. AdmissionId: {AdmissionId}, StudentId: {StudentId}", admissionId.Value, generatedStudentId);

            return Created("", new StudentRegistrationResponse
            {
                RegistrationId = SchoolAdmissions.Core.Utilities.IdentityGuidParser.ParseGuid(admissionId.Value),
                Status = "Pending Review",
                RegistrationDate = DateTimeOffset.UtcNow,
                StudentId = generatedStudentId
            });
        }
        catch (DomainException ex)
        {
            logger.LogError(ex, "Domain exception during student registration.");
            return BadRequest(DomainError(ex));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception during student registration.");
            return BadRequest(new ErrorResponse
            {
                Error = "Bad Request",
                Detail = ex.Message,
                TraceId = HttpContext.TraceIdentifier
            });
        }
    }
}
