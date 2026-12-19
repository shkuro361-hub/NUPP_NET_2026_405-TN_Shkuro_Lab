namespace UniversityManagement.Infrastructure.Models;

// StudentId є одночасно PK та FK: один профіль для одного студента.
public class StudentProfileModel
{
    public int StudentId { get; set; }
    public string GroupName { get; set; } = string.Empty;
    public int StudyYear { get; set; }
    public StudentModel Student { get; set; } = null!;
}
