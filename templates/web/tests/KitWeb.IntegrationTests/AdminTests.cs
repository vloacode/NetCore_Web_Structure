using System.Net;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace KitWeb.IntegrationTests;

/// <summary>Administración de usuarios y roles desde las páginas de Admin/.</summary>
[Collection(nameof(WebCollection))]
public sealed class AdminTests(WebFactory factory) : IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task UsersIndex_AsAdmin_ListsTheSeededAdmin()
    {
        var admin = await factory.CreateAdminBrowserAsync();

        var page = await admin.GetDocumentAsync("/Admin/Users");

        page.Body!.TextContent.ShouldContain(TestUsers.AdminEmail);
    }

    [Fact]
    public async Task CreateUser_SendsSetPasswordEmail()
    {
        var admin = await factory.CreateAdminBrowserAsync();

        var response = await admin.SubmitFormAsync("/Admin/Users/Create", new Dictionary<string, string>
        {
            ["Input.Email"] = "creado@test.local",
            ["Input.FirstName"] = "Ana"
        });

        response.ShouldRedirectTo("/Admin/Users/Details/");
        factory.Emails.Sent.ShouldContain(e => e.To == "creado@test.local");
    }

    [Fact]
    public async Task CreateRole_WithPermission_IsSaved()
    {
        var admin = await factory.CreateAdminBrowserAsync();

        var response = await admin.SubmitFormAsync("/Admin/Roles/Create", new Dictionary<string, string>
        {
            ["Input.Name"] = "Auditor",
            ["Input.Permissions"] = "audit.read"
        });

        response.ShouldRedirectTo("/Admin/Roles");
        var claims = await factory.QueryAsync(db => db.RoleClaims
            .Where(c => db.Roles.Any(r => r.Id == c.RoleId && r.Name == "Auditor"))
            .Select(c => c.ClaimValue)
            .ToListAsync());
        claims.ShouldBe(["audit.read"]);
    }

    [Fact]
    public async Task CreateRole_WithInvalidName_ShowsValidationError()
    {
        var admin = await factory.CreateAdminBrowserAsync();

        var response = await admin.SubmitFormAsync("/Admin/Roles/Create", new Dictionary<string, string> { ["Input.Name"] = "con espacios" });

        await response.ShouldShowErrorAsync("El nombre solo admite letras");
    }

    [Fact]
    public async Task Details_OfMissingUser_Returns404()
    {
        var admin = await factory.CreateAdminBrowserAsync();

        var response = await admin.GetAsync($"/Admin/Users/Details/{default(EntityKey)}", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
