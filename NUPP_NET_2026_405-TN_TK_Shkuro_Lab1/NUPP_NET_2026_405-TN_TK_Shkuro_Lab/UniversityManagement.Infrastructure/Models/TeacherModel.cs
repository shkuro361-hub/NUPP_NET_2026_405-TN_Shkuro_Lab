namespace UniversityManagement.Infrastructure.Models;

public class TeacherModel : UniversityMemberModel
{
    public string Department { get; set; } = string.Empty;
    public string AcademicTitle { get; set; } = string.Empty;
    public int YearsOfExperience { get; set; }
    public ICollection<CourseModel> Courses { get; set; } = new List<CourseModel>();
}
