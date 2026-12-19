using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using UniversityManagement.Infrastructure.Models;

namespace UniversityManagement.Infrastructure;

public class UniversityManagementContext : IdentityDbContext<ApplicationUser>
{
    // EF DbContext не є thread-safe; спільний шлюз серіалізує операції сервісів.
    internal SemaphoreSlim OperationGate { get; } = new(1, 1);

    public UniversityManagementContext(DbContextOptions<UniversityManagementContext> options)
        : base(options) { }

    public DbSet<UniversityMemberModel> UniversityMembers => Set<UniversityMemberModel>();
    public DbSet<StudentModel> Students => Set<StudentModel>();
    public DbSet<TeacherModel> Teachers => Set<TeacherModel>();
    public DbSet<StudentProfileModel> StudentProfiles => Set<StudentProfileModel>();
    public DbSet<CourseModel> Courses => Set<CourseModel>();
    public DbSet<EnrollmentModel> Enrollments => Set<EnrollmentModel>();

    public static DbContextOptions<UniversityManagementContext> Options(string path) =>
        new DbContextOptionsBuilder<UniversityManagementContext>()
            .UseSqlite(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
            {
                DataSource = Path.GetFullPath(path),
                ForeignKeys = true
            }.ToString()).Options;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // TPT: похідні типи мають власні таблиці з PK/FK на базовий тип.
        modelBuilder.Entity<UniversityMemberModel>(b =>
        {
            b.UseTptMappingStrategy();
            b.ToTable("UniversityMembers");
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.DomainId).IsUnique();
            b.Property(x => x.FullName).IsRequired().HasMaxLength(150);
            b.Property(x => x.Email).IsRequired().HasMaxLength(150);
        });
        modelBuilder.Entity<StudentModel>(b =>
        {
            b.ToTable("Students");
            b.HasIndex(x => x.StudentNumber).IsUnique();
            b.Property(x => x.Speciality).IsRequired().HasMaxLength(100);
            b.HasOne(x => x.Profile).WithOne(x => x.Student)
                .HasForeignKey<StudentProfileModel>(x => x.StudentId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<TeacherModel>(b =>
        {
            b.ToTable("Teachers");
            b.Property(x => x.Department).IsRequired().HasMaxLength(100);
            b.Property(x => x.AcademicTitle).IsRequired().HasMaxLength(100);
        });
        modelBuilder.Entity<StudentProfileModel>(b =>
        {
            b.ToTable("StudentProfiles");
            b.HasKey(x => x.StudentId);
            b.Property(x => x.GroupName).IsRequired().HasMaxLength(30);
        });
        modelBuilder.Entity<CourseModel>(b =>
        {
            b.ToTable("Courses");
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.DomainId).IsUnique();
            b.HasIndex(x => x.CourseCode).IsUnique();
            b.Property(x => x.Title).IsRequired().HasMaxLength(150);
            b.Property(x => x.CourseCode).IsRequired().HasMaxLength(30);
            b.HasOne(x => x.Teacher).WithMany(x => x.Courses)
                .HasForeignKey(x => x.TeacherId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<EnrollmentModel>(b =>
        {
            b.ToTable("Enrollments");
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.DomainId).IsUnique();
            // M:N студентів і курсів через асоціативну сутність.
            b.HasIndex(x => new { x.StudentId, x.CourseId }).IsUnique();
            b.HasOne(x => x.Student).WithMany(x => x.Enrollments)
                .HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Course).WithMany(x => x.Enrollments)
                .HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
            b.Property(x => x.Status).IsRequired().HasMaxLength(30);
        });
    }
}

public class UniversityManagementContextFactory : IDesignTimeDbContextFactory<UniversityManagementContext>
{
    public UniversityManagementContext CreateDbContext(string[] args)
    {
        // dotnet ef виконується з каталогу startup-проєкту, тому знаходимо корінь solution.
        var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (directory.Parent is not null && !File.Exists(
                   Path.Combine(directory.FullName, "UniversityManagement.sln")))
            directory = directory.Parent;

        var solutionRoot = File.Exists(Path.Combine(directory.FullName, "UniversityManagement.sln"))
            ? directory.FullName : Directory.GetCurrentDirectory();
        return new(UniversityManagementContext.Options(
            Environment.GetEnvironmentVariable("UNIVERSITY_DB_PATH")
            ?? Path.Combine(solutionRoot, "university-lab3.db")));
    }
}
