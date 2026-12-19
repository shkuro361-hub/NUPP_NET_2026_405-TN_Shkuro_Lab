using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversityManagement.Common;
using UniversityManagement.Infrastructure;
using UniversityManagement.MVC.Models;

namespace UniversityManagement.MVC.Controllers;

[Authorize(Roles = UniversityRoles.Staff)]
public sealed class StudentsController(UniversityManagementContext context, ICrudServiceAsync<Student> service) : Controller
{
    public async Task<IActionResult> Index(string? search)
    {
        var query = context.Students.AsNoTracking().Include(s => s.Profile).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            query = query.Where(s => s.FullName.Contains(search) || s.Speciality.Contains(search));
        }
        ViewBag.Search = search;
        return View(await query.OrderBy(s => s.StudentNumber).ToListAsync());
    }

    [Authorize(Roles = UniversityRoles.Administrator)]
    [HttpGet]
    public IActionResult Create() => View(new StudentForm());

    [Authorize(Roles = UniversityRoles.Administrator)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StudentForm form)
    {
        if (!ModelState.IsValid) return View(form);
        if (await service.CreateAsync(Map(form)))
        {
            TempData["Notice"] = "Студента додано.";
            return RedirectToAction(nameof(Index));
        }
        ModelState.AddModelError("", "Номер студента вже існує або дані некоректні.");
        return View(form);
    }

    [Authorize(Roles = UniversityRoles.Administrator)]
    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        try
        {
            var s = await service.ReadAsync(id);
            ViewBag.Id = id;
            return View(new StudentForm
            {
                FullName = s.FullName, Email = s.Email, StudentNumber = s.StudentNumber,
                Speciality = s.Speciality, AverageGrade = s.AverageGrade
            });
        }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [Authorize(Roles = UniversityRoles.Administrator)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, StudentForm form)
    {
        ViewBag.Id = id;
        try { await service.ReadAsync(id); }
        catch (KeyNotFoundException) { return NotFound(); }
        if (!ModelState.IsValid) return View(form);
        var s = Map(form);
        s.Id = id;
        if (await service.UpdateAsync(s))
        {
            TempData["Notice"] = "Дані студента оновлено.";
            return RedirectToAction(nameof(Index));
        }
        ModelState.AddModelError("", "Не вдалося оновити запис. Перевірте унікальність номера.");
        return View(form);
    }

    [Authorize(Roles = UniversityRoles.Administrator)]
    [HttpGet]
    public async Task<IActionResult> Delete(Guid id)
    {
        try { return View(await service.ReadAsync(id)); }
        catch (KeyNotFoundException) { return NotFound(); }
    }

    [Authorize(Roles = UniversityRoles.Administrator)]
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(Guid id)
    {
        Student student;
        try { student = await service.ReadAsync(id); }
        catch (KeyNotFoundException) { return NotFound(); }
        TempData["Notice"] = await service.RemoveAsync(student)
            ? "Студента видалено." : "Не вдалося видалити студента.";
        return RedirectToAction(nameof(Index));
    }

    private static Student Map(StudentForm form) => new(form.FullName.Trim(), form.Email.Trim(),
        form.StudentNumber, form.Speciality.Trim(), form.AverageGrade!.Value);
}
