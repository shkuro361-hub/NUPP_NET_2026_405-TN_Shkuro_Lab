using System.ComponentModel.DataAnnotations;

namespace UniversityManagement.MVC.Models;

public sealed class StudentForm
{
    [Display(Name = "ПІБ"), Required(ErrorMessage = "Вкажіть ім’я."), StringLength(150)]
    public string FullName { get; set; } = "";
    [Display(Name = "Електронна пошта"), Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = "";
    [Display(Name = "Номер студента"), Range(1, int.MaxValue)]
    public int StudentNumber { get; set; }
    [Display(Name = "Спеціальність"), Required, StringLength(100)]
    public string Speciality { get; set; } = "";
    [Display(Name = "Середній бал"), Required, Range(0, 100)]
    public double? AverageGrade { get; set; }
}
