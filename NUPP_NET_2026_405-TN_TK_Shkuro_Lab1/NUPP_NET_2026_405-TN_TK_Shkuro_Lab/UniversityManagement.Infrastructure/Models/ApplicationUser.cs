using Microsoft.AspNetCore.Identity;

namespace UniversityManagement.Infrastructure.Models;

// Обліковий запис не є академічною сутністю StudentModel або TeacherModel.
public sealed class ApplicationUser : IdentityUser
{
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
