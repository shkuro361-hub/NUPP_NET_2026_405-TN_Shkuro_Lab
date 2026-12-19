using Microsoft.AspNetCore.Authorization;
using UniversityManagement.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using UniversityManagement.Common;
using UniversityManagement.REST.Models;

namespace UniversityManagement.REST.Controllers;

[ApiController]
[Authorize(Roles = UniversityRoles.Staff)]
[Route("api/students")]
public sealed class StudentsController(ICrudServiceAsync<Student> service)
    : CrudController<Student, StudentModel, StudentWriteModel>(service)
{
    [Authorize(Roles = UniversityRoles.Administrator)]
    public override Task<ActionResult<StudentModel>> Create([FromBody] StudentWriteModel request) => base.Create(request);

    [Authorize(Roles = UniversityRoles.Administrator)]
    public override Task<IActionResult> Update(Guid id, [FromBody] StudentWriteModel request) => base.Update(id, request);

    [Authorize(Roles = UniversityRoles.Administrator)]
    public override Task<IActionResult> Delete(Guid id) => base.Delete(id);

    protected override StudentModel ToDto(Student s) =>
        new(s.Id, s.FullName, s.Email, s.StudentNumber, s.Speciality, s.AverageGrade);

    protected override Student ToDomain(StudentWriteModel r, Student? previous) =>
        new(r.FullName.Trim(), r.Email.Trim(), r.StudentNumber, r.Speciality.Trim(), r.AverageGrade!.Value);
}
