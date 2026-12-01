namespace KitWeb.Web;

/// <summary>
/// Nombre y política de las cookies del sitio (antiforgery y, con seguridad, la sesión de Identity).
/// Por defecto solo viajan por HTTPS y llevan el prefijo <c>__Host-</c> (el navegador exige Secure, Path=/ y sin Domain).
/// <c>Cookies:AllowHttp = true</c> las deja viajar por HTTP sin el prefijo: solo para probar en local sin certificado
/// (docker compose en http://localhost:8080). Fuera de Development hace fallar el arranque (<see cref="EnsureAllowed"/>).
/// </summary>
public static class SiteCookies
{
    public const string AllowHttpKey = "Cookies:AllowHttp";

    public static bool AllowHttp(IConfiguration configuration) => configuration.GetValue<bool>(AllowHttpKey);

    /// <summary>"__Host-KitWeb.{suffix}" o, con Cookies:AllowHttp, "KitWeb.{suffix}".</summary>
    public static string Name(IConfiguration configuration, string suffix)
        => AllowHttp(configuration) ? $"KitWeb.{suffix}" : $"__Host-KitWeb.{suffix}";

    public static CookieSecurePolicy SecurePolicy(IConfiguration configuration)
        => AllowHttp(configuration) ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;

    /// <summary>Cookies por HTTP solo en Development: en cualquier otro entorno es un error de configuración.</summary>
    public static void EnsureAllowed(IConfiguration configuration, IHostEnvironment environment)
    {
        if (AllowHttp(configuration) && !environment.IsDevelopment())
            throw new InvalidOperationException($"{AllowHttpKey} solo se permite en Development (standards/09).");
    }
}
