namespace KitWeb.Web.Middleware;

public static class SecurityHeadersMiddleware
{
    /// <summary>
    /// Content-Security-Policy estricta: solo scripts, estilos e imágenes del propio sitio, sin inline ni CDN (standards/09).
    /// Por eso Bootstrap y jQuery van en wwwroot/lib y todo el JS propio en wwwroot/js. Nada de style="" ni onclick="" en las vistas.
    /// </summary>
    public const string ContentSecurityPolicy =
        "default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; font-src 'self'; connect-src 'self'; " +
        "form-action 'self'; frame-ancestors 'none'; base-uri 'self'; object-src 'none'";

    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        var headers = context.Response.Headers;
        headers.XContentTypeOptions = "nosniff";
        headers.XFrameOptions = "DENY";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Cross-Origin-Opener-Policy"] = "same-origin";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        headers.ContentSecurityPolicy = ContentSecurityPolicy;

        await next();
    });
}
