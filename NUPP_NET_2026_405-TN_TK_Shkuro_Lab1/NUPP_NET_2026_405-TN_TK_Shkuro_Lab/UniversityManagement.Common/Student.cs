namespace UniversityManagement.Common;

public delegate void StudentCreatedHandler(Student student);

public class Student : UniversityMember
{
    private static int _createdCount;
    private static int _nextStudentNumber = 40500;

    // Статичний конструктор виконується один раз для типу
    static Student()
    {
        _createdCount = 0;
    }

    public int StudentNumber { get; set; }
    public string Speciality { get; set; }
    public double AverageGrade { get; set; }

    // Подія повідомляє про створення екземпляра Student
    public static event StudentCreatedHandler? StudentCreated;

    public static int CreatedCount => Volatile.Read(ref _createdCount);

    // Конструктор похідного класу
    public Student(string fullName, string email, int studentNumber, string speciality, double averageGrade)
        : base(fullName, email)
    {
        StudentNumber = studentNumber;
        Speciality = speciality;
        AverageGrade = averageGrade;
        Interlocked.Increment(ref _createdCount);
        StudentCreated?.Invoke(this);
    }

    // Random.Shared та Interlocked безпечні при паралельному створенні.
    public static Student CreateNew()
    {
        int number = Interlocked.Increment(ref _nextStudentNumber);
        string[] specialities = { "Комп'ютерні науки", "Інженерія ПЗ", "Кібербезпека" };
        return new Student($"Студент {number}", $"student{number}@example.com",
            number, specialities[Random.Shared.Next(specialities.Length)],
            Random.Shared.Next(400, 1001) / 10.0);
    }

    // Статичний метод
    public static bool IsPassingGrade(double grade) => grade >= 60.0;

    public override string GetDetails() =>
        $"Студент: {FullName}; №: {StudentNumber}; спеціальність: {Speciality}; середній бал: {AverageGrade:F1}";
}
