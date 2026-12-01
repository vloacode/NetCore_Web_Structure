using Microsoft.AspNetCore.Mvc;
using KitWeb.Application.Common.Security;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Authorization;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Admin.Roles;

[HasPermission(Permissions.Roles.Read)]
public sealed class IndexModel(IRoleService roles) : KitPageModel
{
    public IReadOnlyList<RoleDto> Roles { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var result = await roles.GetAllAsync(ct);
        if (result.IsFailure) return PageWithError(result.Error);
        Roles = result.Value;
        return Page();
    }
}
