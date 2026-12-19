using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UniversityManagement.Common;

namespace UniversityManagement.Infrastructure;

public static class UniversityDependencyInjection
{
    // Один DbContext і набір репозиторіїв на HTTP-запит.
    public static IServiceCollection AddUniversityData(this IServiceCollection services, string databasePath)
    {
        var connection = new SqliteConnectionStringBuilder
        {
            DataSource = Path.GetFullPath(databasePath), ForeignKeys = true
        }.ToString();
        services.AddDbContext<UniversityManagementContext>(o => o.UseSqlite(connection));
        services.AddScoped(typeof(IDatabaseRepository<>), typeof(EfRepository<>));
        services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
        services.AddScoped<UniversityServices>();
        services.AddScoped<ICrudServiceAsync<Student>>(s => s.GetRequiredService<UniversityServices>().Students);
        services.AddScoped<ICrudServiceAsync<Teacher>>(s => s.GetRequiredService<UniversityServices>().Teachers);
        services.AddScoped<ICrudServiceAsync<Course>>(s => s.GetRequiredService<UniversityServices>().Courses);
        services.AddScoped<ICrudServiceAsync<Enrollment>>(s => s.GetRequiredService<UniversityServices>().Enrollments);
        return services;
    }

    public static string ResolveDatabasePath(string contentRoot)
    {
        var configured = Environment.GetEnvironmentVariable("UNIVERSITY_DB_PATH");
        if (!string.IsNullOrWhiteSpace(configured)) return Path.GetFullPath(configured);
        for (var directory = new DirectoryInfo(contentRoot); directory != null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "UniversityManagement.sln")))
                return Path.Combine(directory.FullName, "university-lab3.db");
        return Path.Combine(contentRoot, "university-lab3.db");
    }

    public static async Task MigrateUniversityDatabaseAsync(this IServiceProvider provider)
    {
        using var scope = provider.CreateScope();
        await scope.ServiceProvider.GetRequiredService<UniversityManagementContext>().Database.MigrateAsync();
    }
}
