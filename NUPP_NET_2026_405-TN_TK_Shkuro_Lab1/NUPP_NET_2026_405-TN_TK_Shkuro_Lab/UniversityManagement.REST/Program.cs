using UniversityManagement.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "UniversityManagement REST API", Version = "v1",
        Description = "CRUD API: студенти, викладачі, курси та записи на курси."
    });
});
builder.Services.AddUniversityData(UniversityDependencyInjection.ResolveDatabasePath(builder.Environment.ContentRootPath));

var app = builder.Build();
await app.Services.MigrateUniversityDatabaseAsync();
app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "UniversityManagement v1"));
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapControllers();
app.Run();
