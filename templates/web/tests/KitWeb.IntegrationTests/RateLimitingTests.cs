using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using KitWeb.Application.Common;

namespace KitWeb.IntegrationTests;

/// <summary>Rate limiting (standards/09) con límites bajos y la IP del cliente simulada por header.</summary>
[Collection(nameof(WebCollection))]
public sealed class RateLimitingTests(WebFactory factory)
{
    private const string IpHeader = "X-Test-Ip";

    [Theory]
    [InlineData("203.0.113.7", "203.0.113.7")]
    [InlineData("::ffff:203.0.113.7", "203.0.113.7")]
    [InlineData("2001:db8:1:2:aaaa::1", "2001:db8:1:2::/64")]
    [InlineData("2001:db8:1:2:bbbb::9", "2001:db8:1:2::/64")]
    [InlineData("2001:db8:1:3::1", "2001:db8:1:3::/64")]
    public static void PartitionKey_GroupsIpv6By64(string address, string expected)
        => ClientIpPartition.GetKey(IPAddress.Parse(address)).ShouldBe(expected);

    [Fact]
    public async Task Global_SameIpv6Block_SharesTheLimit()
    {
        await using var app = WithLimit("RateLimiting:GlobalPermitLimit", 2);

        (await GetAsync(app, "/health/live", "2001:db8::1")).ShouldBe(HttpStatusCode.OK);
        (await GetAsync(app, "/health/live", "2001:db8::2")).ShouldBe(HttpStatusCode.OK);
        (await GetAsync(app, "/health/live", "2001:db8::3")).ShouldBe(HttpStatusCode.TooManyRequests);
        (await GetAsync(app, "/health/live", "2001:db8:0:1::1")).ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Global_OnlyRealStaticFilesAreExempt()
    {
        await using var app = WithLimit("RateLimiting:GlobalPermitLimit", 1);

        for (var i = 0; i < 5; i++)
            (await GetAsync(app, "/css/site.css", "203.0.113.7")).ShouldBe(HttpStatusCode.OK);
        (await GetAsync(app, "/no-existe.js", "203.0.113.7")).ShouldBe(HttpStatusCode.NotFound);
        (await GetAsync(app, "/no-existe.js", "203.0.113.7")).ShouldBe(HttpStatusCode.TooManyRequests);
        (await GetAsync(app, "/css/site.css", "203.0.113.7")).ShouldBe(HttpStatusCode.OK);
    }
#if (security)

    [Fact]
    public async Task AccountForm_OverTheLimit_Returns429OnlyForPosts()
    {
        await using var app = WithLimit("RateLimiting:AccountPermitLimit", 1);
        using var browser = CreateBrowser(app, "203.0.113.7");
        var login = new Dictionary<string, string> { ["Input.Email"] = "nadie@test.local", ["Input.Password"] = "Incorrecta#123" };

        (await browser.SubmitFormAsync("/Account/Login", login)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var rejected = await browser.SubmitFormAsync("/Account/Login", login);

        rejected.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        rejected.Headers.RetryAfter!.Delta!.Value.ShouldBeGreaterThan(TimeSpan.Zero);
        (await browser.GetAsync("/Account/Login", TestContext.Current.CancellationToken)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }
#endif

    private WebApplicationFactory<Program> WithLimit(string key, int limit) => factory.WithWebHostBuilder(builder =>
    {
        builder.UseSetting(key, limit.ToString(System.Globalization.CultureInfo.InvariantCulture));
        builder.ConfigureTestServices(services => services.AddSingleton<IStartupFilter, TestClientIp>());
    });

    private static HttpClient CreateBrowser(WebApplicationFactory<Program> app, string ip)
    {
        var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add(IpHeader, ip);
        return client;
    }

    private static async Task<HttpStatusCode> GetAsync(WebApplicationFactory<Program> app, string url, string ip)
    {
        using var client = CreateBrowser(app, ip);
        return (await client.GetAsync(url, TestContext.Current.CancellationToken)).StatusCode;
    }

    private sealed class TestClientIp : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse(context.Request.Headers[IpHeader].ToString());
                return nextMiddleware(context);
            });
            next(app);
        };
    }
}
