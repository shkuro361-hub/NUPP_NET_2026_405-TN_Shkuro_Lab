using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using UniversityManagement.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using UniversityManagement.Common;
using UniversityManagement.REST.Models;

namespace UniversityManagement.REST.Controllers;

[ApiController]
[Authorize(Roles = UniversityRoles.Staff)]
[Route("api/courses")]
public sealed class CoursesController(ICrudServiceAsync<Course> service, ICrudServiceAsync<Teacher> teachers)
    : CrudController<Course, CourseModel, CourseWriteModel>(service)
{
    [AllowAnonymous]
    public override Task<ActionResult<IEnumerable<CourseModel>>> GetAll(
        [FromQuery, Range(1, int.MaxValue)] int? page = null,
        [FromQuery, Range(1, 100)] int? amount = null) => base.GetAll(page, amount);

    [AllowAnonymous]
    public override Task<ActionResult<CourseModel>> Get(Guid id) => base.Get(id);

    protected override CourseModel ToDto(Course c) =>
        new(c.Id, c.Title, c.CourseCode, c.Credits, c.InstructorId!.Value, c.InstructorName);

    protected override Course ToDomain(CourseWriteModel r, Course? previous) =>
        new(r.Title.Trim(), r.CourseCode.Trim(), r.Credits, "") { InstructorId = r.TeacherId };

    protected override async Task<string?> ReferenceErrorAsync(CourseWriteModel r) =>
        await ExistsAsync(teachers, r.TeacherId) ? null : "Вказаного викладача не існує.";
}
