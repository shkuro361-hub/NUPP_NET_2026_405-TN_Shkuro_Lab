using UniversityManagement.Infrastructure.Models;

namespace UniversityManagement.MVC.Models;

public record DashboardViewModel(int Students, int Teachers, int Courses, int Enrollments,
    IReadOnlyList<StudentModel> RecentStudents, IReadOnlyList<CourseModel> CourseList);
