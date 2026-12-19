using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversityManagement.Infrastructure;

namespace UniversityManagement.MVC.Controllers;

public sealed class CatalogController(UniversityManagementContext context) : Controller
{
    [Authorize(Roles = UniversityRoles.All)]
    public async Task<IActionResult> Teachers() =>
        View(await context.Teachers.AsNoTracking().OrderBy(t => t.FullName).ToListAsync());

    [AllowAnonymous]
    public async Task<IActionResult> Courses() =>
        View(await context.Courses.AsNoTracking().Include(c => c.Teacher).OrderBy(c => c.CourseCode).ToListAsync());

    [Authorize(Roles = UniversityRoles.Staff)]
    public async Task<IActionResult> Enrollments() =>
        View(await context.Enrollments.AsNoTracking().Include(e => e.Student)
            .Include(e => e.Course).OrderBy(e => e.Student.FullName).ThenBy(e => e.Course.Title).ToListAsync());
}
