using Microsoft.AspNetCore.Mvc;
using UniversityManagement.Common;
using UniversityManagement.REST.Models;

namespace UniversityManagement.REST.Controllers;

[ApiController]
[Route("api/teachers")]
public sealed class TeachersController(ICrudServiceAsync<Teacher> service)
    : CrudController<Teacher, TeacherModel, TeacherWriteModel>(service)
{
    protected override TeacherModel ToDto(Teacher t) =>
        new(t.Id, t.FullName, t.Email, t.Department, t.AcademicTitle, t.YearsOfExperience);

    protected override Teacher ToDomain(TeacherWriteModel r, Teacher? previous) =>
        new(r.FullName.Trim(), r.Email.Trim(), r.Department.Trim(), r.AcademicTitle.Trim(), r.YearsOfExperience!.Value);
}
