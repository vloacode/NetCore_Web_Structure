using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using KitWeb.Application.Common.Security;
using KitWeb.Extensions;
using KitWeb.Infrastructure.Identity;

namespace KitWeb.IntegrationTests;

/// <summary>Protecciones que no se notan en el uso normal: si alguna se quita, estos tests fallan (standards/05 y 09).</summary>
[Collection(nameof(WebCollection))]
public sealed class SecurityHardeningTests(WebFactory factory) : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await factory.ResetDatabaseAsync();
    public async ValueTask DisposeAsync() => await factory.ResetDatabaseAsync();   // no deja al admin bloqueado para otras clases

    [Theory]
    [InlineData(TestUsers.AdminEmail)]
    [InlineData("nuevo@test.local")]
    public async Task Register_WeakPassword_FailsWhetherOrNotTheEmailExists(string email)
    {
        var response = await factory.CreateBrowser().SubmitFormAsync("/Account/Register", new Dictionary<string, string>
        {
            ["Input.Email"] = email,
            ["Input.Password"] = "aaaaaaaa",
            ["Input.ConfirmPassword"] = "aaaaaaaa"
        });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);   // vuelve al formulario con el error
        factory.Emails.Sent.ShouldBeEmpty();
    }

    [Fact]
    public async Task Admin_WithoutTwoFactor_IsSentToEnableIt()
    {
        await using var app = factory.WithWebHostBuilder(b => b.UseSetting("Security:RequireAdminTwoFactor", "true"));
        using var browser = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        (await browser.SubmitFormAsync("/Account/Login", new Dictionary<string, string>
        {
            ["Input.Email"] = TestUsers.AdminEmail,
            ["Input.Password"] = TestUsers.AdminPassword
        })).ShouldRedirectTo("/");

        (await browser.GetAsync("/Admin/Users", Ct)).ShouldRedirectTo("/Account/AccessDenied");
        var denied = await browser.GetDocumentAsync("/Account/AccessDenied");
        denied.QuerySelector("a[href='/Account/Manage/EnableAuthenticator']").ShouldNotBeNull();
        (await browser.GetAsync("/Account/Manage/EnableAuthenticator", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ClaimsOfUserWithTwoFactor_SatisfyTheAdminRequirement()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var admin = (await users.FindByEmailAsync(TestUsers.AdminEmail))!;
        var principals = scope.ServiceProvider.GetRequiredService<IUserClaimsPrincipalFactory<AppUser>>();
        var required = new ConfigurationBuilder().Build();   // sin configurar, se exige

        AdminTwoFactor.IsMissing(await principals.CreateAsync(admin), required).ShouldBeTrue();
        await users.SetTwoFactorEnabledAsync(admin, true);
        AdminTwoFactor.IsMissing(await principals.CreateAsync(admin), required).ShouldBeFalse();
    }

    [Fact]
    public async Task RecoveryCodes_RequireThePassword()
    {
        var browser = await factory.CreateAdminBrowserAsync();
        await factory.QueryAsync(db => db.Users.ExecuteUpdateAsync(s => s.SetProperty(u => u.TwoFactorEnabled, true)));
        const string url = "/Account/Manage/TwoFactor?handler=RegenerateCodes";

        await (await browser.SubmitFormAsync(url, new Dictionary<string, string> { ["Input.Password"] = "Incorrecta#123" }))
            .ShouldShowErrorAsync("La contraseña actual es incorrecta.");
        (await browser.SubmitFormAsync(url, new Dictionary<string, string> { ["Input.Password"] = TestUsers.AdminPassword }))
            .ShouldRedirectTo("/Account/Manage/RecoveryCodes");
    }

    [Fact]
    public async Task PasswordReset_DoesNotRemoveTheLockOfAnAdministrator()
    {
        const string newPassword = "Nueva#Pass98765";
        await factory.QueryAsync(db => db.Users.ExecuteUpdateAsync(s => s.SetProperty(u => u.LockoutEnd, DateTimeOffset.MaxValue)));
        var browser = factory.CreateBrowser();
        await browser.SubmitFormAsync("/Account/ForgotPassword", new Dictionary<string, string> { ["Input.Email"] = TestUsers.AdminEmail });
        var link = factory.Emails.Sent.Single(e => e.To == TestUsers.AdminEmail).Link;
        (await browser.SubmitFormAsync(link, new Dictionary<string, string> { ["Input.Password"] = newPassword, ["Input.ConfirmPassword"] = newPassword }))
            .ShouldRedirectTo("/Account/Login");

        var response = await browser.SubmitFormAsync("/Account/Login", new Dictionary<string, string>
        {
            ["Input.Email"] = TestUsers.AdminEmail,
            ["Input.Password"] = newPassword
        });

        await response.ShouldShowErrorAsync("Email o contraseña incorrectos.");
    }

    [Fact]
    public void Production_WithDevelopmentSettings_ReportsEveryProblem()
    {
        var problems = ProductionReadiness.FindProblems(factory.Services, new ConfigurationBuilder().Build());

        problems.ShouldContain(p => p.StartsWith("AllowedHosts", StringComparison.Ordinal));
        problems.ShouldContain(p => p.StartsWith("DataProtection", StringComparison.Ordinal));
#if (!smtpEmail)
        problems.ShouldContain(p => p.StartsWith("Email", StringComparison.Ordinal));
#endif
    }

    [Fact]
    public static void DataProtectionKeys_WithCertificate_AreEncryptedAndReadableAfterRestart()
    {
        var folder = Directory.CreateTempSubdirectory("kitweb-keys-");
        try
        {
            using var rsa = RSA.Create(2048);
            using var certificate = new CertificateRequest("CN=tests", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
                .CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DataProtection:CertificateBase64"] = Convert.ToBase64String(certificate.Export(X509ContentType.Pkcs12, "clave")),
                ["DataProtection:CertificatePassword"] = "clave"
            }).Build();
            IDataProtector CreateProtector() => new ServiceCollection().AddLogging().AddDataProtection()
                .PersistKeysToFileSystem(folder).ProtectKeysFromConfiguration(configuration)
                .Services.BuildServiceProvider().GetDataProtectionProvider().CreateProtector("test");

            var secret = CreateProtector().Protect("hola");

            CreateProtector().Unprotect(secret).ShouldBe("hola");
            var key = File.ReadAllText(folder.GetFiles("key-*.xml").Single().FullName);
            key.ShouldContain("EncryptedData");
            key.ShouldNotContain("<masterKey");
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
