using Microsoft.AspNetCore.Authorization;
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversityManagement.Infrastructure;
using UniversityManagement.MVC.Models;

namespace UniversityManagement.MVC.Controllers;

[Authorize(Roles = UniversityRoles.Staff)]
public sealed class HomeController(UniversityManagementContext context) : Controller
{
    public async Task<IActionResult> Index()
    {
        return View(new DashboardViewModel(
            await context.Students.CountAsync(), await context.Teachers.CountAsync(),
            await context.Courses.CountAsync(), await context.Enrollments.CountAsync(),
            await context.Students.AsNoTracking().Include(s => s.Profile).OrderBy(s => s.StudentNumber).Take(5).ToListAsync(),
            await context.Courses.AsNoTracking().Include(c => c.Teacher).OrderBy(c => c.CourseCode).Take(5).ToListAsync()));
    }

    [AllowAnonymous]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
