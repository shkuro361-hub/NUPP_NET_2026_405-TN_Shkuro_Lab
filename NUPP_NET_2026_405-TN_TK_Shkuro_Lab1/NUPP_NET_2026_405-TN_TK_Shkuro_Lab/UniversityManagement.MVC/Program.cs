using UniversityManagement.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();
builder.Services.AddUniversityData(UniversityDependencyInjection.ResolveDatabasePath(builder.Environment.ContentRootPath));

var app = builder.Build();
await app.Services.MigrateUniversityDatabaseAsync();
if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/Home/Error");
app.UseStaticFiles();
app.UseRouting();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();
