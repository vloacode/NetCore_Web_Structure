using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using KitWeb.Application.Common.Paging;
using KitWeb.Application.Common.Security;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Authorization;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Admin.Users;

[HasPermission(Permissions.Users.Read)]
public sealed class IndexModel(IUserAdminService users) : KitPageModel
{
    [BindProperty(SupportsGet = true)] public UserFilter Filter { get; set; } = new();
    public PagedResult<UserSummaryDto> Users { get; private set; } = new([], 1, 20, 0);
    public IEnumerable<SelectListItem> RoleOptions { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var result = await users.GetPagedAsync(Filter, ct);
        if (result.IsFailure) return PageWithError(result.Error);

        Users = result.Value;
        RoleOptions = (await users.GetRoleNamesAsync(ct)).Select(r => new SelectListItem(r, r));
        return Page();
    }
}
