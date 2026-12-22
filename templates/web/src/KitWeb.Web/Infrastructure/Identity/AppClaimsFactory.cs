using KitWeb.Application.Common.Security;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace KitWeb.Infrastructure.Identity;

/// <summary>Agrega a la sesión si el usuario tiene 2FA activa (lo exige <see cref="AdminTwoFactor"/> a los administradores).</summary>
public sealed class AppClaimsFactory(UserManager<AppUser> userManager, RoleManager<AppRole> roleManager, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<AppUser, AppRole>(userManager, roleManager, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        if (user.TwoFactorEnabled)
            identity.AddClaim(new Claim(AdminTwoFactor.ClaimType, "true"));
        return identity;
    }
}
