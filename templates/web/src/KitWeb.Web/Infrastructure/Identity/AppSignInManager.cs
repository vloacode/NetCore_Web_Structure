using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace KitWeb.Infrastructure.Identity;

/// <summary>
/// SignInManager del kit: además de lo estándar (email confirmado, lockout), un usuario desactivado por un administrador
/// (<see cref="AppUser.IsActive"/> = false) no puede iniciar sesión. Desactivarlo también cambia su security stamp,
/// así que las sesiones abiertas caen en la siguiente validación (Security:StampValidationMinutes).
/// </summary>
public sealed class AppSignInManager(
    UserManager<AppUser> userManager,
    IHttpContextAccessor contextAccessor,
    IUserClaimsPrincipalFactory<AppUser> claimsFactory,
    IOptions<IdentityOptions> optionsAccessor,
    ILogger<SignInManager<AppUser>> logger,
    IAuthenticationSchemeProvider schemes,
    IUserConfirmation<AppUser> confirmation)
    : SignInManager<AppUser>(userManager, contextAccessor, claimsFactory, optionsAccessor, logger, schemes, confirmation)
{
    public override async Task<bool> CanSignInAsync(AppUser user)
        => user.IsActive && await base.CanSignInAsync(user);
}
