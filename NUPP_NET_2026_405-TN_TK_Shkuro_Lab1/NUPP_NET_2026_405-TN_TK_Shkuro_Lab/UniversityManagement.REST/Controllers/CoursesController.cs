using Microsoft.AspNetCore.Mvc;
using UniversityManagement.Common;
using UniversityManagement.REST.Models;

namespace UniversityManagement.REST.Controllers;

[ApiController]
[Route("api/courses")]
public sealed class CoursesController(ICrudServiceAsync<Course> service, ICrudServiceAsync<Teacher> teachers)
    : CrudController<Course, CourseModel, CourseWriteModel>(service)
{
    protected override CourseModel ToDto(Course c) =>
        new(c.Id, c.Title, c.CourseCode, c.Credits, c.InstructorId!.Value, c.InstructorName);

    protected override Course ToDomain(CourseWriteModel r, Course? previous) =>
        new(r.Title.Trim(), r.CourseCode.Trim(), r.Credits, "") { InstructorId = r.TeacherId };

    protected override async Task<string?> ReferenceErrorAsync(CourseWriteModel r) =>
        await ExistsAsync(teachers, r.TeacherId) ? null : "Вказаного викладача не існує.";
}
