using System.Net;
using Microsoft.EntityFrameworkCore;
using Shouldly;

namespace KitWeb.IntegrationTests;

/// <summary>Casos mínimos de cuenta (standards/12): login, bloqueo, registro con confirmación, recuperación y acceso.</summary>
[Collection(nameof(WebCollection))]
public sealed class AccountTests(WebFactory factory) : IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Login_WithValidCredentials_RedirectsAndOpensSession()
    {
        var browser = factory.CreateBrowser();

        var response = await browser.SubmitFormAsync("/Account/Login?returnUrl=%2FAccount%2FManage", Form(TestUsers.AdminEmail, TestUsers.AdminPassword));

        response.ShouldRedirectTo("/Account/Manage");
        (await browser.GetAsync("/Account/Manage", TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Login_WithExternalReturnUrl_RedirectsHome()
    {
        var response = await factory.CreateBrowser().SubmitFormAsync("/Account/Login?returnUrl=https%3A%2F%2Fevil.example",
            Form(TestUsers.AdminEmail, TestUsers.AdminPassword));

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.ShouldBe("/");
    }

    [Fact]
    public async Task Login_WithWrongPassword_ShowsGenericError()
    {
        var response = await factory.CreateBrowser().SubmitFormAsync("/Account/Login", Form(TestUsers.AdminEmail, "Incorrecta#123"));

        await response.ShouldShowErrorAsync("Email o contraseña incorrectos.");
    }

    [Fact]
    public async Task Login_FiveWrongPasswords_LocksTheAccountWithoutRevealingIt()
    {
        var browser = factory.CreateBrowser();
        for (var i = 0; i < 5; i++)
            await browser.SubmitFormAsync("/Account/Login", Form(TestUsers.AdminEmail, "Incorrecta#123"));

        var response = await browser.SubmitFormAsync("/Account/Login", Form(TestUsers.AdminEmail, TestUsers.AdminPassword));

        await response.ShouldShowErrorAsync("Email o contraseña incorrectos.");
        factory.Emails.Sent.ShouldContain(e => e.To == TestUsers.AdminEmail);
    }

    [Fact]
    public async Task ProtectedPage_WithoutSession_RedirectsToLogin()
    {
        var response = await factory.CreateBrowser().GetAsync("/Account/Manage", TestContext.Current.CancellationToken);

        response.ShouldRedirectTo("/Account/Login");
    }

    [Fact]
    public async Task AdminPage_AsUserWithoutPermission_RedirectsToAccessDenied()
    {
        var browser = await factory.CreateUserBrowserAsync();

        var response = await browser.GetAsync("/Admin/Users", TestContext.Current.CancellationToken);

        response.ShouldRedirectTo("/Account/AccessDenied");
    }

    [Fact]
    public async Task Register_ThenConfirmEmail_AllowsLogin()
    {
        var browser = factory.CreateBrowser();
        const string email = "nuevo@test.local";

        var registered = await browser.SubmitFormAsync("/Account/Register", new Dictionary<string, string>
        {
            ["Input.Email"] = email,
            ["Input.Password"] = TestUsers.UserPassword,
            ["Input.ConfirmPassword"] = TestUsers.UserPassword
        });
        registered.ShouldRedirectTo("/Account/RegisterConfirmation");

        // Sin confirmar no entra (el motivo solo se explica a quien conoce la contraseña).
        await (await browser.SubmitFormAsync("/Account/Login", Form(email, TestUsers.UserPassword)))
            .ShouldShowErrorAsync("Debe confirmar su email");

        var confirmation = factory.Emails.Sent.Single(e => e.To == email);
        var confirmed = await browser.GetDocumentAsync(confirmation.Link);
        confirmed.Body!.TextContent.ShouldContain("Tu email quedó confirmado");

        (await browser.SubmitFormAsync("/Account/Login", Form(email, TestUsers.UserPassword))).ShouldRedirectTo("/");
    }

    [Fact]
    public async Task ForgotPassword_ThenReset_AllowsLoginWithNewPassword()
    {
        var browser = factory.CreateBrowser();
        const string newPassword = "Nueva#Pass98765";

        (await browser.SubmitFormAsync("/Account/ForgotPassword", new Dictionary<string, string> { ["Input.Email"] = TestUsers.AdminEmail }))
            .ShouldRedirectTo("/Account/ForgotPasswordConfirmation");

        var link = factory.Emails.Sent.Single(e => e.To == TestUsers.AdminEmail).Link;
        var reset = await browser.SubmitFormAsync(link, new Dictionary<string, string>
        {
            ["Input.Password"] = newPassword,
            ["Input.ConfirmPassword"] = newPassword
        });
        reset.ShouldRedirectTo("/Account/Login");

        (await browser.SubmitFormAsync("/Account/Login", Form(TestUsers.AdminEmail, newPassword))).ShouldRedirectTo("/");
    }

    [Fact]
    public async Task ForgotPassword_WithUnknownEmail_RespondsTheSameAndSendsNothing()
    {
        var response = await factory.CreateBrowser().SubmitFormAsync("/Account/ForgotPassword",
            new Dictionary<string, string> { ["Input.Email"] = "nadie@test.local" });

        response.ShouldRedirectTo("/Account/ForgotPasswordConfirmation");
        factory.Emails.Sent.ShouldBeEmpty();
    }

    [Fact]
    public async Task DeactivatedUser_CannotLogIn()
    {
        await factory.CreateConfirmedUserAsync("inactivo@test.local", TestUsers.UserPassword);
        await factory.QueryAsync(db => db.Users.Where(u => u.Email == "inactivo@test.local")
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.IsActive, false)));

        var response = await factory.CreateBrowser().SubmitFormAsync("/Account/Login", Form("inactivo@test.local", TestUsers.UserPassword));

        await response.ShouldShowErrorAsync("La cuenta está desactivada.");
    }

    private static Dictionary<string, string> Form(string email, string password) => new()
    {
        ["Input.Email"] = email,
        ["Input.Password"] = password
    };
}
