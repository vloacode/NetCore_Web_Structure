using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using KitWeb.Application.Common.Security;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Authorization;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Admin.Roles;

[HasPermission(Permissions.Roles.Manage)]
public sealed class CreateModel(IRoleService roles, IValidator<RoleInput> validator) : KitPageModel
{
    [BindProperty] public RoleInput Input { get; set; } = new();
    public IReadOnlyList<string> AvailablePermissions => roles.GetAvailablePermissions();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!await ValidateAsync(validator, Input, ct))
            return Page();

        var result = await roles.CreateAsync(Input, ct);
        return result.IsSuccess ? RedirectWithMessage("./Index", "Rol creado.") : PageWithError(result.Error);
    }
}
