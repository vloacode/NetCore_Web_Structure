using Microsoft.EntityFrameworkCore;
using KitWeb.Extensions;
using KitWeb.Infrastructure.Persistence;
using KitWeb.Web;
using KitWeb.Web.Middleware;

var builder = WebApplication.CreateBuilder(args);
builder.AddLocalSettings();   // appsettings.{Entorno}.local.json: configuración de esta máquina, no se sube a git

// Límites de Kestrel y sin header "Server" (standards/09).
builder.WebHost.ConfigureKestrel(o =>
{
    o.AddServerHeader = false;
    o.Limits.MaxRequestBodySize = 10 * 1024 * 1024;   // 10 MB; subir solo en páginas de archivos con [RequestSizeLimit]
});

// ---------- Servicios: cada línea es un área (Extensions/) ----------
builder.Services
    .AddPersistence(builder.Configuration)          // EF Core, Unit of Work, auditoría, Data Protection, health check de la BD
#if (security)
    .AddSecurity(builder.Configuration)             // Identity local con cookie, 2FA, permisos
#endif
    .AddApplication()                               // validadores + services de Features/ (registro automático)
    .AddWebUi(builder.Configuration)                // Razor Pages, convenciones de autorización, antiforgery, cultura, rate limiting
    .AddObservability(builder.Configuration);       // OpenTelemetry

var app = builder.Build();
app.EnsureProductionReady();   // fuera de desarrollo, una configuración insegura no arranca (standards/13)
SiteCookies.EnsureAllowed(app.Configuration, app.Environment);   // Cookies:AllowHttp solo en Development

// ---------- Pipeline HTTP (el orden importa) ----------
if (app.Configuration.GetValue<bool>("ReverseProxy:Enabled"))
    app.UseForwardedHeaders();   // primero: el resto del pipeline (rate limit, logs, HTTPS, cookies) ve la IP y el esquema reales

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Error");       // página con el trace id, sin detalles internos (standards/08)
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Status/{0}");   // 404, 403… con el layout del sitio
app.UseTraceIdHeader();                      // X-Trace-Id en cada respuesta (standards/10)
app.UseSecurityHeaders();                    // CSP estricta, nosniff, frame, referrer (standards/09)

app.UseHttpsRedirection();
app.UseRequestLocalization();                // cultura fija del sitio (WebExtensions, standards/15)
app.UseRouting();
#if (security)
app.UseAuthentication();
#endif
app.UseRateLimiter();
app.UseAuthorization();
app.UseRequestTimeouts();                    // 504 si un request supera RequestTimeouts:DefaultSeconds (standards/04)

app.MapStaticAssets();                       // wwwroot con fingerprint y caché (Bootstrap y jQuery locales, sin CDN)
app.MapRazorPages().WithStaticAssets();
app.MapHealthChecks("/health/live", new() { Predicate = _ => false });                      // proceso vivo
app.MapHealthChecks("/health/ready", new() { Predicate = c => c.Tags.Contains("ready") });   // dependencias listas

// ---------- Arranque ----------
// Migraciones al arrancar: solo en desarrollo y tests. En producción van en el pipeline de despliegue (standards/13).
if (app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

#if (security)
await DatabaseSeeder.SeedAsync(app.Services);   // roles, permisos y admin
#endif
await app.RunAsync();

public partial class Program;   // para WebApplicationFactory en tests de integración
