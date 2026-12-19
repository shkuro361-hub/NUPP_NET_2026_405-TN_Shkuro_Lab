using Microsoft.AspNetCore.Authorization;
using UniversityManagement.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using UniversityManagement.Common;
using UniversityManagement.REST.Models;

namespace UniversityManagement.REST.Controllers;

[ApiController]
[Authorize(Roles = UniversityRoles.All)]
[Route("api/teachers")]
public sealed class TeachersController(ICrudServiceAsync<Teacher> service)
    : CrudController<Teacher, TeacherModel, TeacherWriteModel>(service)
{
    [Authorize(Roles = UniversityRoles.Administrator)]
    public override Task<ActionResult<TeacherModel>> Create([FromBody] TeacherWriteModel request) => base.Create(request);

    [Authorize(Roles = UniversityRoles.Administrator)]
    public override Task<IActionResult> Update(Guid id, [FromBody] TeacherWriteModel request) => base.Update(id, request);

    [Authorize(Roles = UniversityRoles.Administrator)]
    public override Task<IActionResult> Delete(Guid id) => base.Delete(id);

    protected override TeacherModel ToDto(Teacher t) =>
        new(t.Id, t.FullName, t.Email, t.Department, t.AcademicTitle, t.YearsOfExperience);

    protected override Teacher ToDomain(TeacherWriteModel r, Teacher? previous) =>
        new(r.FullName.Trim(), r.Email.Trim(), r.Department.Trim(), r.AcademicTitle.Trim(), r.YearsOfExperience!.Value);
}
