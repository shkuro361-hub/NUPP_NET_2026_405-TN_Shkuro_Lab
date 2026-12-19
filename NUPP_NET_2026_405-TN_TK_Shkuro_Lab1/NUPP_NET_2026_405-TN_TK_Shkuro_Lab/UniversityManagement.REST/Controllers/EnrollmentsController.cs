using Microsoft.AspNetCore.Authorization;
using UniversityManagement.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using UniversityManagement.Common;
using UniversityManagement.REST.Models;

namespace UniversityManagement.REST.Controllers;

[ApiController]
[Authorize(Roles = UniversityRoles.Staff)]
[Route("api/enrollments")]
public sealed class EnrollmentsController(ICrudServiceAsync<Enrollment> service,
    ICrudServiceAsync<Student> students, ICrudServiceAsync<Course> courses)
    : CrudController<Enrollment, EnrollmentModel, EnrollmentWriteModel>(service)
{
    protected override EnrollmentModel ToDto(Enrollment e) =>
        new(e.Id, e.StudentId, e.CourseId, e.EnrolledAt, e.Status);

    protected override Enrollment ToDomain(EnrollmentWriteModel r, Enrollment? previous) =>
        new(r.StudentId, r.CourseId, r.Status) { EnrolledAt = previous?.EnrolledAt ?? DateTime.UtcNow };

    protected override async Task<string?> ReferenceErrorAsync(EnrollmentWriteModel r)
    {
        if (!await ExistsAsync(students, r.StudentId)) return "Вказаного студента не існує.";
        return await ExistsAsync(courses, r.CourseId) ? null : "Вказаного курсу не існує.";
    }
}
