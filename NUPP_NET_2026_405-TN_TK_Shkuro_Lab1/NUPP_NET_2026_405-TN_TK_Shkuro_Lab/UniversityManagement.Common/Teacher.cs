namespace UniversityManagement.Common;

public class Teacher : UniversityMember
{
    private static int _nextNumber;

    public string Department { get; set; }
    public string AcademicTitle { get; set; }
    public int YearsOfExperience { get; set; }

    // Конструктор похідного класу
    public Teacher(string fullName, string email, string department, string academicTitle, int yearsOfExperience)
        : base(fullName, email)
    {
        Department = department;
        AcademicTitle = academicTitle;
        YearsOfExperience = yearsOfExperience;
    }

    public static Teacher CreateNew()
    {
        int number = Interlocked.Increment(ref _nextNumber);
        string[] departments = { "Комп'ютерні науки", "Математика", "Інженерія ПЗ" };
        string[] titles = { "Асистент", "Доцент", "Професор" };
        return new Teacher($"Викладач {number}", $"teacher{number}@example.com",
            departments[Random.Shared.Next(departments.Length)],
            titles[Random.Shared.Next(titles.Length)], Random.Shared.Next(1, 41));
    }

    public override string GetDetails() =>
        $"Викладач: {FullName}; кафедра: {Department}; посада/звання: {AcademicTitle}; досвід: {YearsOfExperience} р.";
}
