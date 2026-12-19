using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.OpenApi.Models;
using UniversityManagement.Infrastructure;
using UniversityManagement.Infrastructure.Models;
using UniversityManagement.REST;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "UniversityManagement REST API", Version = "v1",
        Description = "Лабораторна №5: Identity, Bearer-токени та рольова авторизація."
    });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer",
        Description = "Вставте accessToken з POST /auth/login без префікса Bearer."
    });
    options.OperationFilter<AuthorizationOperationFilter>();
});
builder.Services.AddUniversityData(UniversityDependencyInjection.ResolveDatabasePath(builder.Environment.ContentRootPath));
builder.Services.AddIdentityApiEndpoints<ApplicationUser>(UniversityIdentity.Configure)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<UniversityManagementContext>()
    .AddUserManager<UniversityUserManager>();
builder.Services.Configure<BearerTokenOptions>(IdentityConstants.BearerScheme, options =>
{
    options.BearerTokenExpiration = TimeSpan.FromMinutes(15);
    options.RefreshTokenExpiration = TimeSpan.FromDays(7);
});
builder.Services.AddAuthorization(options =>
{
    var bearerPolicy = new AuthorizationPolicyBuilder(IdentityConstants.BearerScheme)
        .RequireAuthenticatedUser().Build();
    options.DefaultPolicy = bearerPolicy;
    options.AddPolicy("UniversityBearer", bearerPolicy);
});
var keyPath = Environment.GetEnvironmentVariable("UNIVERSITY_KEYS_PATH");
if (!string.IsNullOrWhiteSpace(keyPath))
    builder.Services.AddDataProtection().SetApplicationName("UniversityManagement.REST")
        .PersistKeysToFileSystem(Directory.CreateDirectory(keyPath));

var app = builder.Build();
await app.Services.MigrateUniversityDatabaseAsync();
await app.Services.SeedUniversityIdentityAsync();
app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "UniversityManagement v1"));
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
var auth = app.MapGroup("/auth").WithTags("Identity");
auth.MapIdentityApi<ApplicationUser>();
auth.MapGet("/me", async (System.Security.Claims.ClaimsPrincipal principal, UserManager<ApplicationUser> users) =>
{
    var user = await users.GetUserAsync(principal);
    if (user is null) return Results.Unauthorized();
    return Results.Ok(new { user.Id, user.Email, user.CreatedAtUtc, Roles = await users.GetRolesAsync(user) });
}).RequireAuthorization();
app.MapControllers();
app.Run();
