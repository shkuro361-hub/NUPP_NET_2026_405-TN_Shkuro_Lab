using System.ComponentModel.DataAnnotations;

namespace UniversityManagement.REST.Models;

public record StudentModel(Guid Id, string FullName, string Email, int StudentNumber,
    string Speciality, double AverageGrade);

// Окремий контракт запису; ключ генерує сервер.
public sealed class StudentWriteModel
{
    [Required, StringLength(150)] public string FullName { get; set; } = "";
    [Required, EmailAddress, StringLength(150)] public string Email { get; set; } = "";
    [Range(1, int.MaxValue)] public int StudentNumber { get; set; }
    [Required, StringLength(100)] public string Speciality { get; set; } = "";
    [Required, Range(0, 100)] public double? AverageGrade { get; set; }
}
