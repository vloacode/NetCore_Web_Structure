using System.ComponentModel.DataAnnotations;

namespace KitWeb.Infrastructure.Identity;

public sealed class AppUrlOptions
{
    public const string SectionName = "App";

    /// <summary>
    /// URL pública del sitio (https://miapp.com). Los enlaces de los emails se arman con ella y no con el Host del request:
    /// así un Host falso no puede envenenar un enlace de recuperación de contraseña (standards/05).
    /// </summary>
    [Required, Url] public string BaseUrl { get; init; } = string.Empty;

    /// <summary>Nombre mostrado en el sitio y en las apps autenticadoras (Google/Microsoft Authenticator).</summary>
    [Required] public string AppName { get; init; } = "KitWeb";
}

public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public string? AdminEmail { get; init; }
    public string? AdminPassword { get; init; }   // user-secrets
}
