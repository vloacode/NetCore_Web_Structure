using System.Globalization;
using System.Net;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.WebEncoders;
#if (security)
using Microsoft.AspNetCore.RateLimiting;
#endif
using KitWeb.Web;
using KitWeb.Web.Formatting;

namespace KitWeb.Extensions;

public static class WebExtensions
{
    /// <summary>Política de rate limiting para los formularios de cuenta (login, registro, recuperar contraseña).</summary>
    public const string AccountFormsPolicy = "account-forms";
#if (security)

    private static readonly string[] _rateLimitedAccountPages =
        ["/Account/Login", "/Account/LoginWith2fa", "/Account/LoginWithRecoveryCode",
         "/Account/Register", "/Account/ForgotPassword", "/Account/ResendEmailConfirmation"];
#endif

    /// <summary>Razor Pages, convenciones de autorización, antiforgery, cultura, Forwarded Headers, timeouts y rate limiting.</summary>
    public static IServiceCollection AddWebUi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddRazorPages(o =>
        {
#if (security)
            // Todo el sitio exige sesión; lo anónimo se declara explícitamente (standards/06).
            o.Conventions.AuthorizeFolder("/");
            o.Conventions.AllowAnonymousToPage("/Index");
            o.Conventions.AllowAnonymousToPage("/Error");
            o.Conventions.AllowAnonymousToPage("/Status");
            o.Conventions.AllowAnonymousToFolder("/Account");
            o.Conventions.AuthorizeFolder("/Account/Manage");

            // Login, registro y recuperación: límite estricto por IP (solo cuenta los POST).
            foreach (var page in _rateLimitedAccountPages)
                o.Conventions.AddPageApplicationModelConvention(page, m => m.EndpointMetadata.Add(new EnableRateLimitingAttribute(AccountFormsPolicy)));
#endif
        })
        .AddMvcOptions(o =>
        {
            // La validación la hace FluentValidation en el handler: sin el [Required] implícito de MVC para string no nullable.
            o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

            // Errores de conversión del model binding (texto en un campo numérico, fecha inválida…) en español.
            var m = o.ModelBindingMessageProvider;
            m.SetAttemptedValueIsInvalidAccessor((value, field) => $"El valor '{value}' no es válido para {field}.");
            m.SetMissingBindRequiredValueAccessor(field => $"Falta el valor de {field}.");
            m.SetMissingKeyOrValueAccessor(() => "El valor es obligatorio.");
            m.SetMissingRequestBodyRequiredValueAccessor(() => "Faltan los datos del formulario.");
            m.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"El valor '{value}' no es válido.");
            m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "El valor no es válido.");
            m.SetNonPropertyValueMustBeANumberAccessor(() => "El campo debe ser un número.");
            m.SetUnknownValueIsInvalidAccessor(field => $"El valor de {field} no es válido.");
            m.SetValueIsInvalidAccessor(value => $"El valor '{value}' no es válido.");
            m.SetValueMustBeANumberAccessor(field => $"El campo {field} debe ser un número.");
            m.SetValueMustNotBeNullAccessor(field => $"El campo {field} es obligatorio.");
        });

        // Antiforgery: Razor Pages valida el token en todo POST. Cookie solo por HTTPS (SiteCookies) y sin acceso desde JS.
        services.AddAntiforgery(o =>
        {
            o.Cookie.Name = SiteCookies.Name(configuration, "Antiforgery");
            o.Cookie.SecurePolicy = SiteCookies.SecurePolicy(configuration);
            o.Cookie.SameSite = SameSiteMode.Strict;
        });

        // Razor escribe tildes y eñes tal cual (sin esto salen como &#xE1;). Sigue codificando <, >, & y comillas.
        services.Configure<WebEncoderOptions>(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

        // Cultura fija del sitio: números, fechas y mensajes de validación salen igual para todos los usuarios.
        // Con una cultura de coma decimal (es-ES), la validación de cliente de jQuery necesita un parser extra (standards/15).
        var culture = new CultureInfo(configuration["Localization:Culture"] ?? "es-PR");
        services.Configure<RequestLocalizationOptions>(o =>
        {
            o.DefaultRequestCulture = new RequestCulture(culture);
            o.SupportedCultures = [culture];
            o.SupportedUICultures = [culture];
            o.RequestCultureProviders.Clear();
        });

        // Fechas: se guardan en UTC y se muestran en la zona horaria del sitio (App:TimeZone).
        services.AddSingleton<DisplayTime>();

        // Detrás de un reverse proxy o balanceador (Nginx, YARP, Azure Front Door…): IP real del cliente y esquema HTTPS.
        // Solo se confía en los proxies declarados; se activa con ReverseProxy:Enabled (standards/13a).
        services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
            o.ForwardLimit = 1;   // un solo salto de proxy: el cliente no puede falsificar su IP con X-Forwarded-For
            foreach (var proxy in configuration.GetSection("ReverseProxy:KnownProxies").Get<string[]>() ?? [])
                o.KnownProxies.Add(IPAddress.Parse(proxy));
            foreach (var network in configuration.GetSection("ReverseProxy:KnownNetworks").Get<string[]>() ?? [])
                o.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
        });

        // Tiempo máximo por request (504 si se pasa): una consulta lenta no deja la conexión colgada.
        services.AddRequestTimeouts(o => o.DefaultPolicy = new RequestTimeoutPolicy
        {
            Timeout = TimeSpan.FromSeconds(configuration.GetValue("RequestTimeouts:DefaultSeconds", 30)),
            TimeoutStatusCode = StatusCodes.Status504GatewayTimeout
        });

        // Límites por minuto; configurables (los tests de integración los suben en WebFactory).
        var globalLimit = configuration.GetValue("RateLimiting:GlobalPermitLimit", 300);
#if (security)
        var accountLimit = configuration.GetValue("RateLimiting:AccountPermitLimit", 10);
#endif
        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.OnRejected = (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                return ValueTask.CompletedTask;
            };

            // Límite global por usuario (con sesión) o por IP. Los archivos estáticos (css, js, imágenes) no cuentan.
            o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
                Path.HasExtension(ctx.Request.Path.Value)
                    ? RateLimitPartition.GetNoLimiter("static")
                    : RateLimitPartition.GetFixedWindowLimiter(
                        ctx.User.Identity?.IsAuthenticated == true
                            ? "user:" + ctx.User.Identity.Name
                            : "ip:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown"),
                        _ => new FixedWindowRateLimiterOptions { PermitLimit = globalLimit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));

#if (security)
            // Formularios de cuenta: límite estricto por IP, solo para los POST (ver la página no consume intentos).
            o.AddPolicy(AccountFormsPolicy, ctx => HttpMethods.IsPost(ctx.Request.Method)
                ? RateLimitPartition.GetFixedWindowLimiter(
                    ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = accountLimit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 })
                : RateLimitPartition.GetNoLimiter("get"));
#endif
        });

        return services;
    }
}
