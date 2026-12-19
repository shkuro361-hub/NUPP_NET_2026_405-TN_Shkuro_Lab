using System.ComponentModel.DataAnnotations;

namespace UniversityManagement.REST.Models;

public record EnrollmentModel(Guid Id, Guid StudentId, Guid CourseId, DateTime EnrolledAt, string Status);

public sealed class EnrollmentWriteModel
{
    public Guid StudentId { get; set; }
    public Guid CourseId { get; set; }
    [Required, RegularExpression("^(Active|Completed|Cancelled)$")]
    public string Status { get; set; } = "";
}
