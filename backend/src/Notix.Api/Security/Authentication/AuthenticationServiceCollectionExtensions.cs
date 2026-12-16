using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Notix.Api.Models.Enums;
using Notix.Api.Security.Authorization;

namespace Notix.Api.Security.Authentication;

public static class AuthenticationServiceCollectionExtensions
{
    public static IServiceCollection AddNotixAuthentication(this IServiceCollection services, IHostEnvironment environment)
    {
        CookieSecurePolicy securePolicy = environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "Notix.Auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.SecurePolicy = securePolicy;
                options.ExpireTimeSpan = TimeSpan.FromDays(7);

                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = 401;
                    return context.Response.WriteAsJsonAsync(new { error = "You must be logged in." });
                };

                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = 403;
                    return context.Response.WriteAsJsonAsync(new { error = "You do not have permission to perform this action." });
                };
            });

        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-XSRF-TOKEN";
            options.Cookie.Name = "Notix.Antiforgery";
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = securePolicy;
        });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(Policies.AnyUser,
                new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

            options.AddPolicy(Policies.BuyerOrSeller,
                new AuthorizationPolicyBuilder().RequireRole(UserRole.Buyer.ToString(), UserRole.Seller.ToString()).Build());

            options.AddPolicy(Policies.SellerOnly,
                new AuthorizationPolicyBuilder().RequireRole(UserRole.Seller.ToString()).Build());

            options.AddPolicy(Policies.AdminOnly,
                new AuthorizationPolicyBuilder().RequireRole(UserRole.Admin.ToString()).Build());
        });

        return services;
    }
}
