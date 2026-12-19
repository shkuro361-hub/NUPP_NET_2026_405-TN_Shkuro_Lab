namespace UniversityManagement.Infrastructure.Models;

public class StudentModel : UniversityMemberModel
{
    public int StudentNumber { get; set; }
    public string Speciality { get; set; } = string.Empty;
    public double AverageGrade { get; set; }
    public StudentProfileModel? Profile { get; set; }
    public ICollection<EnrollmentModel> Enrollments { get; set; } = new List<EnrollmentModel>();
}
