namespace UniversityManagement.Common;

public class Enrollment : IEntity
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public Guid CourseId { get; set; }
    public DateTime EnrolledAt { get; set; }
    public string Status { get; set; }

    public Enrollment(Guid studentId, Guid courseId, string status = "Active")
    {
        Id = Guid.NewGuid();
        StudentId = studentId;
        CourseId = courseId;
        EnrolledAt = DateTime.UtcNow;
        Status = status;
    }

    // Без параметрів: незалежні тестові ідентифікатори.
    public static Enrollment CreateNew() => CreateNew(Guid.NewGuid(), Guid.NewGuid());

    // Для пов'язаної моделі передаємо ідентифікатори наявних об'єктів.
    public static Enrollment CreateNew(Guid studentId, Guid courseId) =>
        new(studentId, courseId, "Active")
        {
            EnrolledAt = DateTime.UtcNow.AddDays(-Random.Shared.Next(0, 366))
        };

    public override string ToString() =>
        $"Запис на курс: студент {StudentId}, курс {CourseId}, статус: {Status}, дата UTC: {EnrolledAt:g}";
}
