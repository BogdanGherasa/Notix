using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Notix.Api.Configuration;
using Notix.Api.Data;
using Notix.Api.Data.Seeding;
using Notix.Api.Exceptions.Middleware;
using Notix.Api.Repositories;
using Notix.Api.Security.Authentication;
using Notix.Api.Security.RateLimiting;
using Notix.Api.Services.Implementations;
using Notix.Api.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddNotixOptions(builder.Configuration, builder.Environment);

builder.Services.AddDbContext<NotixDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddNotixRepositories();
builder.Services.AddScoped<DbSeeder>();
builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddNotixAuthentication(builder.Environment);
builder.Services.AddNotixRateLimiting();

builder.Services.AddControllers(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});
builder.Services.AddOpenApi();

var app = builder.Build();

app.LogNotixConfiguration();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<NotixDbContext>();
    await db.Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<DbSeeder>().SeedAsync();
}

app.UseForwardedHeaders();
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
