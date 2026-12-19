using Microsoft.AspNetCore.Identity;
using UniversityManagement.Infrastructure.Models;
using UniversityManagement.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddUniversityData(UniversityDependencyInjection.ResolveDatabasePath(builder.Environment.ContentRootPath));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(UniversityIdentity.Configure)
    .AddEntityFrameworkStores<UniversityManagementContext>()
    .AddUserManager<UniversityUserManager>();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/Denied";
    options.Cookie.HttpOnly = true;
});
var app = builder.Build();
await app.Services.MigrateUniversityDatabaseAsync();
await app.Services.SeedUniversityIdentityAsync();
if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/Home/Error");
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();
