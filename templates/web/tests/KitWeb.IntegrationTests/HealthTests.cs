using System.Net;
using Shouldly;

namespace KitWeb.IntegrationTests;

/// <summary>Tests base del proyecto: el sitio arranca contra el motor real, responde y aplica la base de seguridad.</summary>
[Collection(nameof(WebCollection))]
public sealed class HealthTests(WebFactory factory)
{
    [Fact]
    public async Task Ready_WithDatabase_Returns200()
    {
        var response = await factory.CreateBrowser().GetAsync("/health/ready", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.Contains("X-Trace-Id").ShouldBeTrue();
    }

    [Fact]
    public async Task Home_Returns200WithStrictContentSecurityPolicy()
    {
        var response = await factory.CreateBrowser().GetAsync("/", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var csp = string.Join(';', response.Headers.GetValues("Content-Security-Policy"));
        csp.ShouldContain("script-src 'self'");
        csp.ShouldNotContain("unsafe-inline");
    }

    [Fact]
    public async Task UnknownPage_Returns404WithSitePage()
    {
        var response = await factory.CreateBrowser().GetAsync("/no-existe", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldContain("Página no encontrada");
    }
#if (security)

    [Fact]
    public async Task Post_WithoutAntiforgeryToken_Returns400()
    {
        var response = await factory.CreateBrowser().PostAsync("/Account/Login",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["Input.Email"] = TestUsers.AdminEmail }),
            TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
#endif
}
