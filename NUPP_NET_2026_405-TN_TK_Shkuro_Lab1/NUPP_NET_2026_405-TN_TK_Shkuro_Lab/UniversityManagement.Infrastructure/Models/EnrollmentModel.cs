namespace UniversityManagement.Infrastructure.Models;

public class EnrollmentModel : IDatabaseEntity
{
    public int Id { get; set; }
    public Guid DomainId { get; set; }
    public int StudentId { get; set; }
    public int CourseId { get; set; }
    public DateTime EnrolledAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public StudentModel Student { get; set; } = null!;
    public CourseModel Course { get; set; } = null!;
}
