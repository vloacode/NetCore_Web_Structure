using KitWeb.Application.Common.Security;
using KitWeb.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace KitWeb.IntegrationTests;

public static class TestUsers
{
    public const string AdminEmail = "admin@test.local";
    public const string AdminPassword = "Test#Pass12345";
    public const string UserPassword = "User#Pass12345";

    /// <summary>Cliente con la sesión del admin sembrado (inició sesión por el formulario real).</summary>
    public static Task<HttpClient> CreateAdminBrowserAsync(this WebFactory factory)
        => factory.CreateSignedInBrowserAsync(AdminEmail, AdminPassword);

    /// <summary>Cliente con sesión de un usuario confirmado con el rol User (sin permisos de administración).</summary>
    public static async Task<HttpClient> CreateUserBrowserAsync(this WebFactory factory, string email = "user@test.local")
    {
        await factory.CreateConfirmedUserAsync(email, UserPassword, AppRoles.User);
        return await factory.CreateSignedInBrowserAsync(email, UserPassword);
    }

    public static async Task CreateConfirmedUserAsync(this WebFactory factory, string email, string password, params string[] roles)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = new AppUser { UserName = email, Email = email, EmailConfirmed = true, CreatedAt = DateTime.UtcNow };
        var created = await users.CreateAsync(user, password);
        if (!created.Succeeded) throw new InvalidOperationException(string.Join("; ", created.Errors.Select(e => e.Description)));
        if (roles.Length > 0) await users.AddToRolesAsync(user, roles);
    }

    public static async Task<HttpClient> CreateSignedInBrowserAsync(this WebFactory factory, string email, string password)
    {
        var browser = factory.CreateBrowser();
        var response = await browser.SubmitFormAsync("/Account/Login", new Dictionary<string, string>
        {
            ["Input.Email"] = email,
            ["Input.Password"] = password
        });
        response.ShouldRedirectTo("/");
        return browser;
    }
}
