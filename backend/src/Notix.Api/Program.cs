using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Notix.Api.Configuration;
using Notix.Api.Data;
using Notix.Api.Data.Seeding;
using Notix.Api.Exceptions.Middleware;
using Notix.Api.Logging;
using Notix.Api.Repositories;
using Notix.Api.Security.Authentication;
using Notix.Api.Security.Captcha;
using Notix.Api.Security.FileValidation;
using Notix.Api.Security.Headers;
using Notix.Api.Security.RateLimiting;
using Notix.Api.Services.Implementations;
using Notix.Api.Services.Interfaces;
using Notix.Api.Storage;
using Serilog;
using Serilog.Events;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
});

builder.Services.AddNotixOptions(builder.Configuration, builder.Environment);

builder.Host.UseSerilog((context, services, configuration) =>
{
    string logsRoot = services.GetRequiredService<IOptions<LogsOptions>>().Value.Root;

    configuration
        .MinimumLevel.Information()
        .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
        .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
        .WriteTo.Console()
        .WriteTo.File(Path.Combine(logsRoot, "app-.log"),
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 14);
});

builder.Services.AddDbContext<NotixDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddNotixRepositories();
builder.Services.AddScoped<DbSeeder>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ILookupService, LookupService>();
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<IMaterialService, MaterialService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IPaymentService, StripePaymentService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<ILibraryService, LibraryService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IAdminMaterialService, AdminMaterialService>();
builder.Services.AddScoped<IAdminUserService, AdminUserService>();
builder.Services.AddScoped<IAdminCatalogService, AdminCatalogService>();
builder.Services.AddSingleton<IActivityLogReader, ActivityLogReader>();
builder.Services.AddSingleton<PdfFileValidator>();
builder.Services.AddSingleton<ImageFileValidator>();
builder.Services.AddSingleton<IFileStorage, LocalFileStorage>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IActivityLogger, SerilogActivityLogger>();
builder.Services.AddHttpClient<ICaptchaVerifier, RecaptchaVerifier>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddNotixAuthentication(builder.Environment);
builder.Services.AddNotixRateLimiting();

builder.Services.AddControllersWithViews(options =>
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
app.UseMiddleware<SecurityHeadersMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    string frontendPath = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "../../../frontend"));
    PhysicalFileProvider frontendFiles = new PhysicalFileProvider(frontendPath);
    app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = frontendFiles });
    app.UseStaticFiles(new StaticFileOptions { FileProvider = frontendFiles });
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
