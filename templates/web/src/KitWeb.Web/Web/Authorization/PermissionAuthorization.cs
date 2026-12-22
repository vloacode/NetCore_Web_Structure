using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using KitWeb.Application.Common.Security;

namespace KitWeb.Web.Authorization;

/// <summary>
/// [HasPermission(Permissions.Users.Read)] → política "permission:users.read". En Razor Pages va en la CLASE del PageModel:
/// los filtros de autorización en métodos handler (OnGet/OnPost) se ignoran (standards/06).
/// </summary>
public sealed class HasPermissionAttribute(string permission) : AuthorizeAttribute(PolicyPrefix + permission)
{
    public const string PolicyPrefix = "permission:";
}

/// <summary>Crea las políticas de permiso al vuelo: no hay que registrar una política por permiso.</summary>
public sealed class PermissionPolicyProvider(IOptions<AuthorizationOptions> options, IConfiguration configuration)
    : DefaultAuthorizationPolicyProvider(options)
{
    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (!policyName.StartsWith(HasPermissionAttribute.PolicyPrefix, StringComparison.OrdinalIgnoreCase))
            return await base.GetPolicyAsync(policyName);

        var permission = policyName[HasPermissionAttribute.PolicyPrefix.Length..];

        return new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .RequireAssertion(ctx => !AdminTwoFactor.IsMissing(ctx.User, configuration)
                                     && (ctx.User.IsInRole(AppRoles.Admin)                 // Admin (con 2FA) pasa todo
                                         || ctx.User.HasClaim(Permissions.ClaimType, permission)))
            .Build();
    }
}
