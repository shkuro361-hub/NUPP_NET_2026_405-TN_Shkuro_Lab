using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using UniversityManagement.Infrastructure.Models;
using UniversityManagement.Infrastructure;
using UniversityManagement.MVC.Models;

namespace UniversityManagement.MVC.Controllers;

public sealed class AccountController(SignInManager<ApplicationUser> signIn,
    UserManager<ApplicationUser> users) : Controller
{
    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl) => View(new LoginForm { ReturnUrl = returnUrl });

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginForm form)
    {
        if (!ModelState.IsValid) return View(form);
        var result = await signIn.PasswordSignInAsync(form.Email, form.Password, false, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", "Не вдалося увійти. Перевірте дані або спробуйте пізніше.");
            return View(form);
        }
        if (Url.IsLocalUrl(form.ReturnUrl)) return LocalRedirect(form.ReturnUrl!);
        var user = await users.FindByEmailAsync(form.Email);
        if (user is not null && await users.IsInRoleAsync(user, UniversityRoles.Student))
            return RedirectToAction("Courses", "Catalog");
        return RedirectToAction("Index", "Home");
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Courses", "Catalog");
    }

    [AllowAnonymous, HttpGet]
    public IActionResult Denied() => View();
}
