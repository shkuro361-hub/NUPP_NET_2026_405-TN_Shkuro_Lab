using System.ComponentModel.DataAnnotations;

namespace UniversityManagement.REST.Models;

public record CourseModel(Guid Id, string Title, string CourseCode, int Credits,
    Guid TeacherId, string InstructorName);

public sealed class CourseWriteModel
{
    [Required, StringLength(150)] public string Title { get; set; } = "";
    [Required, StringLength(30)] public string CourseCode { get; set; } = "";
    [Range(1, 60)] public int Credits { get; set; }
    public Guid TeacherId { get; set; }
}
