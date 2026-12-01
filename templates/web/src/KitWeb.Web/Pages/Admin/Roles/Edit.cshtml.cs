using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using KitWeb.Application.Common.Security;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Authorization;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Admin.Roles;

[HasPermission(Permissions.Roles.Manage)]
public sealed class EditModel(IRoleService roles, IValidator<RoleInput> validator) : KitPageModel
{
    [BindProperty] public RoleInput Input { get; set; } = new();
    public bool IsSystem { get; private set; }
    public IReadOnlyList<string> AvailablePermissions => roles.GetAvailablePermissions();

    public async Task<IActionResult> OnGetAsync(EntityKey id, CancellationToken ct)
    {
        var result = await roles.GetByIdAsync(id, ct);
        if (result.IsFailure) return PageWithError(result.Error);

        var role = result.Value;
        IsSystem = role.IsSystem;
        Input = new RoleInput { Name = role.Name, Description = role.Description, Permissions = [.. role.Permissions] };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(EntityKey id, CancellationToken ct)
    {
        if (!await ValidateAsync(validator, Input, ct))
            return await ReloadAsync(id, ct);

        var result = await roles.UpdateAsync(id, Input, ct);
        if (result.IsSuccess) return RedirectWithMessage("./Index", "Rol actualizado.");

        AddError(result.Error);
        return await ReloadAsync(id, ct);
    }

    public async Task<IActionResult> OnPostDeleteAsync(EntityKey id, CancellationToken ct)
    {
        var result = await roles.DeleteAsync(id, ct);
        if (result.IsSuccess) return RedirectWithMessage("./Index", "Rol eliminado.");

        AddError(result.Error);
        return await OnGetAsync(id, ct);
    }

    private async Task<IActionResult> ReloadAsync(EntityKey id, CancellationToken ct)
    {
        var result = await roles.GetByIdAsync(id, ct);
        if (result.IsFailure) return PageWithError(result.Error);
        IsSystem = result.Value.IsSystem;
        return Page();
    }
}
