using System.ComponentModel.DataAnnotations;

namespace UniversityManagement.REST.Models;

public record TeacherModel(Guid Id, string FullName, string Email, string Department,
    string AcademicTitle, int YearsOfExperience);

public sealed class TeacherWriteModel
{
    [Required, StringLength(150)] public string FullName { get; set; } = "";
    [Required, EmailAddress, StringLength(150)] public string Email { get; set; } = "";
    [Required, StringLength(100)] public string Department { get; set; } = "";
    [Required, StringLength(100)] public string AcademicTitle { get; set; } = "";
    [Required, Range(0, 80)] public int? YearsOfExperience { get; set; }
}
