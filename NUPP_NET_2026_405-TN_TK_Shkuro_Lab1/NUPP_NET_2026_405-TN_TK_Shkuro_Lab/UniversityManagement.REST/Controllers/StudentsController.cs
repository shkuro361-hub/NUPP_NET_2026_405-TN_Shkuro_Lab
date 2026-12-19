using Microsoft.AspNetCore.Mvc;
using UniversityManagement.Common;
using UniversityManagement.REST.Models;

namespace UniversityManagement.REST.Controllers;

[ApiController]
[Route("api/students")]
public sealed class StudentsController(ICrudServiceAsync<Student> service)
    : CrudController<Student, StudentModel, StudentWriteModel>(service)
{
    protected override StudentModel ToDto(Student s) =>
        new(s.Id, s.FullName, s.Email, s.StudentNumber, s.Speciality, s.AverageGrade);

    protected override Student ToDomain(StudentWriteModel r, Student? previous) =>
        new(r.FullName.Trim(), r.Email.Trim(), r.StudentNumber, r.Speciality.Trim(), r.AverageGrade!.Value);
}
