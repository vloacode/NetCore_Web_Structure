using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using KitWeb.Application.Abstractions.Services;
using KitWeb.Application.Features.Auth;
using KitWeb.Infrastructure.Identity;
using KitWeb.Infrastructure.Persistence;
using KitWeb.Web;
using KitWeb.Web.Authorization;

namespace KitWeb.Extensions;

public static class SecurityExtensions
{
    /// <summary>Identity local con cookie + 2FA + permisos (standards/05 y 06).</summary>
    public static IServiceCollection AddSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        services.AddOptions<AppUrlOptions>().BindConfiguration(AppUrlOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<SeedOptions>().BindConfiguration(SeedOptions.SectionName);

        // Identity local con cookie: sin proveedores externos.
        services.AddIdentity<AppUser, AppRole>(o =>
            {
                o.User.RequireUniqueEmail = true;
                o.SignIn.RequireConfirmedEmail = true;

                o.Password.RequiredLength = 8;
                o.Password.RequireDigit = true;
                o.Password.RequireLowercase = true;
                o.Password.RequireUppercase = true;
                o.Password.RequireNonAlphanumeric = true;
                o.Password.RequiredUniqueChars = 4;

                o.Lockout.AllowedForNewUsers = true;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager<AppSignInManager>()
            .AddClaimsPrincipalFactory<AppClaimsFactory>()
            .AddDefaultTokenProviders();   // email confirm, reset password, change email, authenticator (TOTP)

        // Vigencia de los tokens de email (confirmación, reset, cambio de email).
        services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(3));

        // Cada N minutos la cookie se revalida contra la BD: un usuario desactivado, bloqueado o con contraseña nueva
        // pierde las demás sesiones, y los permisos de sus roles se recargan.
        services.AddOptions<SecurityStampValidatorOptions>()
            .Configure<IConfiguration>((o, configuration) =>
                o.ValidationInterval = TimeSpan.FromMinutes(configuration.GetValue("Security:StampValidationMinutes", 5)));

        services.ConfigureApplicationCookie(o =>
        {
            o.Cookie.Name = SiteCookies.Name(configuration, "Auth");
            o.Cookie.HttpOnly = true;
            o.Cookie.SameSite = SameSiteMode.Lax;
            o.ExpireTimeSpan = TimeSpan.FromHours(8);
            o.SlidingExpiration = true;
            o.LoginPath = "/Account/Login";
            o.LogoutPath = "/Account/Logout";
            o.AccessDeniedPath = "/Account/AccessDenied";
        });

        // Todas las cookies de Identity (sesión, 2FA pendiente, "recordar este equipo") solo viajan por HTTPS (SiteCookies).
        var securePolicy = SiteCookies.SecurePolicy(configuration);
        services.PostConfigureAll<CookieAuthenticationOptions>(o => o.Cookie.SecurePolicy = securePolicy);

        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddAuthorization();

        services.AddScoped<AccountEmails>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IUserAdminService, UserAdminService>();
        services.AddScoped<IRoleService, RoleService>();

        services.AddScoped<ISecurityAuditLog, SecurityAuditLog>();
        services.AddScoped<ISecurityEventService, SecurityEventService>();
        services.AddHostedService<SecurityCleanupJob>();   // retención de la bitácora, una vez al día

        return services;
    }
}
