namespace UniversityManagement.Common;

public class Course : IEntity
{
    private static int _nextNumber;

    public Guid Id { get; set; }
    public string Title { get; set; }
    public string CourseCode { get; set; }
    public int Credits { get; set; }
    public string InstructorName { get; set; }
    // GUID викладача для веб-інтерфейсу; старі клієнти можуть передати лише ім’я.
    public Guid? InstructorId { get; set; }

    public Course(string title, string courseCode, int credits, string instructorName)
    {
        Id = Guid.NewGuid();
        Title = title;
        CourseCode = courseCode;
        Credits = credits;
        InstructorName = instructorName;
    }

    public static Course CreateNew() => CreateNew(Teacher.CreateNew().FullName);

    public static Course CreateNew(string instructorName)
    {
        int number = Interlocked.Increment(ref _nextNumber);
        string[] titles = { "Програмування", "Бази даних", "Комп'ютерні мережі" };
        return new Course(titles[Random.Shared.Next(titles.Length)], $"CS-{number:D4}",
            Random.Shared.Next(1, 11), instructorName);
    }

    // Статичний метод для перевірки коректності кількості кредитів
    public static bool IsValidCreditCount(int credits) => credits is >= 1 and <=  ECTSMaximum;

    private const int ECTSMaximum = 60;

    public override string ToString() => $"{Title} [{CourseCode}], {Credits} кредитів, викладач: {InstructorName}";
}
