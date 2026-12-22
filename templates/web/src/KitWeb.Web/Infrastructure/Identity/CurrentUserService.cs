using System.Security.Claims;
using KitWeb.Application.Abstractions.Services;
using KitWeb.Web.Authorization;
using KitWeb.Application.Common.Security;
using KitWeb.Domain.Common;

namespace KitWeb.Infrastructure.Identity;

public sealed class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    private HttpContext? Context => accessor.HttpContext;

    public EntityKey? UserId => EntityKeys.TryParse(Context?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;
    public string? Email => Context?.User.FindFirst(ClaimTypes.Email)?.Value;
    public bool IsAuthenticated => Context?.User.Identity?.IsAuthenticated ?? false;
    public bool IsInRole(string role) => Context?.User.IsInRole(role) ?? false;
    public bool HasPermission(string permission)
        => Context is { } context
           && !AdminTwoFactor.IsMissing(context.User, context.RequestServices.GetRequiredService<IConfiguration>())
           && (IsInRole(AppRoles.Admin) || context.User.HasClaim(Permissions.ClaimType, permission));
    public string? IpAddress => Context?.Connection.RemoteIpAddress?.ToString();
    public string? UserAgent => Context?.Request.Headers.UserAgent.ToString();
}
