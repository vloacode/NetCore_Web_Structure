using Microsoft.AspNetCore.Mvc;
using KitWeb.Application.Common.Security;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Authorization;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Admin.Users;

[HasPermission(Permissions.Users.Read)]
public sealed class DetailsModel(IUserAdminService users) : KitPageModel
{
    public UserDetailDto UserDetail { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(EntityKey id, CancellationToken ct)
    {
        var result = await users.GetByIdAsync(id, ct);
        if (result.IsFailure) return PageWithError(result.Error);
        UserDetail = result.Value;
        return Page();
    }
}
