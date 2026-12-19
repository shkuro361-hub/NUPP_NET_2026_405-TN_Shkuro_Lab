using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using UniversityManagement.Infrastructure.Models;

namespace UniversityManagement.Infrastructure;

public static class UniversityRoles
{
    public const string Administrator = "Administrator";
    public const string Teacher = "Teacher";
    public const string Student = "Student";
    public const string Staff = Administrator + "," + Teacher;
    public const string All = Staff + "," + Student;
}

public sealed class UniversityUserManager(
    IUserStore<ApplicationUser> store, IOptions<IdentityOptions> options,
    IPasswordHasher<ApplicationUser> hasher, IEnumerable<IUserValidator<ApplicationUser>> users,
    IEnumerable<IPasswordValidator<ApplicationUser>> passwords, ILookupNormalizer normalizer,
    IdentityErrorDescriber errors, IServiceProvider services, ILogger<UserManager<ApplicationUser>> logger)
    : UserManager<ApplicationUser>(store, options, hasher, users, passwords, normalizer, errors, services, logger)
{
    // MapIdentityApi використовує цей метод при реєстрації. Самостійно обрати роль не можна.
    public override async Task<IdentityResult> CreateAsync(ApplicationUser user, string password)
    {
        var result = await base.CreateAsync(user, password);
        if (!result.Succeeded) return result;
        var roleResult = await AddToRoleAsync(user, UniversityRoles.Student);
        if (roleResult.Succeeded) return roleResult;
        await DeleteAsync(user);
        return roleResult;
    }
}

public static class UniversityIdentity
{
    public static void Configure(IdentityOptions options)
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 10;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        // Локальна демонстрація не має поштового сервісу.
        options.SignIn.RequireConfirmedEmail = false;
    }

    public static async Task SeedUniversityIdentityAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        foreach (var role in new[] { UniversityRoles.Administrator, UniversityRoles.Teacher, UniversityRoles.Student })
            if (!await roles.RoleExistsAsync(role))
                Ensure(await roles.CreateAsync(new IdentityRole(role)), "Створення ролі");

        await SeedPrivilegedAsync(users, "ADMIN", UniversityRoles.Administrator);
        await SeedPrivilegedAsync(users, "TEACHER", UniversityRoles.Teacher);
    }

    private static async Task SeedPrivilegedAsync(UserManager<ApplicationUser> users, string prefix, string role)
    {
        var email = Environment.GetEnvironmentVariable($"UNIVERSITY_{prefix}_EMAIL");
        var password = Environment.GetEnvironmentVariable($"UNIVERSITY_{prefix}_PASSWORD");
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password)) return;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException($"Вкажіть обидві змінні UNIVERSITY_{prefix}_EMAIL/PASSWORD.");
        var user = await users.FindByEmailAsync(email);
        if (user is not null)
        {
            // Запуск сервера не повинен підвищувати права раніше зареєстрованого користувача.
            if (!await users.IsInRoleAsync(user, role))
                throw new InvalidOperationException($"Обліковий запис {prefix} уже існує без відповідної ролі.");
            return;
        }
        user = new ApplicationUser { UserName = email, Email = email };
        Ensure(await users.CreateAsync(user, password), "Створення привілейованого користувача");
        var assigned = await users.AddToRoleAsync(user, role);
        if (!assigned.Succeeded)
        {
            await users.DeleteAsync(user);
            Ensure(assigned, "Призначення ролі");
        }
        Ensure(await users.RemoveFromRoleAsync(user, UniversityRoles.Student), "Видалення початкової ролі");
    }

    private static void Ensure(IdentityResult result, string action)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(action + ": " + string.Join("; ", result.Errors.Select(e => e.Code)));
    }
}
