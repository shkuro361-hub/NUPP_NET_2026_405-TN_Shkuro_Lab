namespace UniversityManagement.Infrastructure.Models;

public class CourseModel : IDatabaseEntity
{
    public int Id { get; set; }
    public Guid DomainId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CourseCode { get; set; } = string.Empty;
    public int Credits { get; set; }
    public int TeacherId { get; set; }
    public TeacherModel Teacher { get; set; } = null!;
    public ICollection<EnrollmentModel> Enrollments { get; set; } = new List<EnrollmentModel>();
}
