using Microsoft.EntityFrameworkCore;
using Notix.Api.Configuration;
using Notix.Api.Data;
using Notix.Api.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddNotixOptions(builder.Configuration, builder.Environment);

builder.Services.AddDbContext<NotixDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddNotixRepositories();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

app.LogNotixConfiguration();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
