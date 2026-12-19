using System.ComponentModel.DataAnnotations;

namespace UniversityManagement.MVC.Models;

public sealed class LoginForm
{
    [Required, EmailAddress, Display(Name = "Електронна пошта")]
    public string Email { get; set; } = "";
    [Required, DataType(DataType.Password), Display(Name = "Пароль")]
    public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}
