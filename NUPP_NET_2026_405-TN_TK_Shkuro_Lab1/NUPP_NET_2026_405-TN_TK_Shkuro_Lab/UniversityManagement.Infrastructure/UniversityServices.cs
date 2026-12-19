using Microsoft.EntityFrameworkCore;
using UniversityManagement.Common;
using UniversityManagement.Infrastructure.Models;

namespace UniversityManagement.Infrastructure;

// Перетворення між доменною моделлю з ЛР1 (GUID) і моделлю БД (int PK).
public sealed class UniversityServices
{
    public ICrudServiceAsync<Student> Students { get; }
    public ICrudServiceAsync<Teacher> Teachers { get; }
    public ICrudServiceAsync<Course> Courses { get; }
    public ICrudServiceAsync<Enrollment> Enrollments { get; }

    // Конструктор для консольного застосунку ЛР3.
    public UniversityServices(UniversityManagementContext context)
        : this(context, new EfRepository<StudentModel>(context),
            new EfRepository<TeacherModel>(context), new EfRepository<CourseModel>(context),
            new EfRepository<EnrollmentModel>(context)) { }

    // ASP.NET Core надає контекст і репозиторії через DI.
    public UniversityServices(UniversityManagementContext context,
        IDatabaseRepository<StudentModel> students, IDatabaseRepository<TeacherModel> teachers,
        IDatabaseRepository<CourseModel> courses, IDatabaseRepository<EnrollmentModel> enrollments)
    {
        Students = new DatabaseCrudServiceAsync<Student, StudentModel>(context,
            students,
            x => Task.FromResult(new StudentModel
            {
                DomainId = x.Id, FullName = x.FullName, Email = x.Email,
                StudentNumber = x.StudentNumber, Speciality = x.Speciality, AverageGrade = x.AverageGrade,
                Profile = new StudentProfileModel { GroupName = "405-ТН", StudyYear = 4 }
            }),
            m => new Student(m.FullName, m.Email, m.StudentNumber, m.Speciality, m.AverageGrade)
                { Id = m.DomainId });

        Teachers = new DatabaseCrudServiceAsync<Teacher, TeacherModel>(context,
            teachers,
            x => Task.FromResult(new TeacherModel
            {
                DomainId = x.Id, FullName = x.FullName, Email = x.Email,
                Department = x.Department, AcademicTitle = x.AcademicTitle,
                YearsOfExperience = x.YearsOfExperience
            }),
            m => new Teacher(m.FullName, m.Email, m.Department, m.AcademicTitle, m.YearsOfExperience)
                { Id = m.DomainId });

        Courses = new DatabaseCrudServiceAsync<Course, CourseModel>(context,
            courses,
            async x =>
            {
                // Веб-клієнт передає GUID; старий консольний клієнт — ім’я.
                var query = context.Teachers.AsNoTracking();
                var matches = await (x.InstructorId.HasValue
                    ? query.Where(t => t.DomainId == x.InstructorId.Value)
                    : query.Where(t => t.FullName == x.InstructorName))
                    .Take(2).ToListAsync().ConfigureAwait(false);
                if (matches.Count != 1)
                    throw new KeyNotFoundException("Викладача не знайдено або ім'я неоднозначне.");
                var teacher = matches[0];
                return new CourseModel
                {
                    DomainId = x.Id, Title = x.Title, CourseCode = x.CourseCode,
                    Credits = x.Credits, TeacherId = teacher.Id
                };
            },
            m => new Course(m.Title, m.CourseCode, m.Credits, m.Teacher.FullName)
                { Id = m.DomainId, InstructorId = m.Teacher.DomainId });

        Enrollments = new DatabaseCrudServiceAsync<Enrollment, EnrollmentModel>(context,
            enrollments,
            async x =>
            {
                var student = await context.Students.AsNoTracking()
                    .SingleOrDefaultAsync(s => s.DomainId == x.StudentId).ConfigureAwait(false)
                    ?? throw new KeyNotFoundException("Студента не знайдено.");
                var course = await context.Courses.AsNoTracking()
                    .SingleOrDefaultAsync(c => c.DomainId == x.CourseId).ConfigureAwait(false)
                    ?? throw new KeyNotFoundException("Курс не знайдено.");
                return new EnrollmentModel
                {
                    DomainId = x.Id, StudentId = student.Id, CourseId = course.Id,
                    EnrolledAt = x.EnrolledAt, Status = x.Status
                };
            },
            m => new Enrollment(m.Student.DomainId, m.Course.DomainId, m.Status)
                { Id = m.DomainId, EnrolledAt = m.EnrolledAt });
    }
}
