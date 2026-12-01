using Shouldly;
using KitWeb.Application.Features.Auth;

namespace KitWeb.IntegrationTests;

[Collection(nameof(WebCollection))]
public sealed class SecurityAuditTests(WebFactory factory) : IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task FailedLogin_IsRecordedAndVisibleToAdmin()
    {
        await factory.CreateBrowser().SubmitFormAsync("/Account/Login", new Dictionary<string, string>
        {
            ["Input.Email"] = TestUsers.AdminEmail,
            ["Input.Password"] = "Incorrecta#123"
        });
        var admin = await factory.CreateAdminBrowserAsync();

        var page = await admin.GetDocumentAsync($"/Admin/SecurityEvents?Filter.Type={SecurityEventTypes.LoginFailed}");

        var rows = page.QuerySelectorAll("tbody tr");
        rows.Length.ShouldBe(1);
        rows[0].TextContent.ShouldContain(TestUsers.AdminEmail);
        rows[0].TextContent.ShouldContain("Contraseña incorrecta");
    }

    [Fact]
    public async Task SecurityEvents_WithoutSession_RedirectsToLogin()
    {
        var response = await factory.CreateBrowser().GetAsync("/Admin/SecurityEvents", TestContext.Current.CancellationToken);

        response.ShouldRedirectTo("/Account/Login");
    }
}
