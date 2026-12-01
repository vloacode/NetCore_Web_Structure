using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using KitWeb.Application.Common.Security;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Authorization;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Admin.Users;

[HasPermission(Permissions.Users.Manage)]
public sealed class CreateModel(IUserAdminService users, IValidator<CreateUserInput> validator) : KitPageModel
{
    [BindProperty] public CreateUserInput Input { get; set; } = new();
    public IReadOnlyList<string> AvailableRoles { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken ct)
    {
        AvailableRoles = await users.GetRoleNamesAsync(ct);
        Input.Roles = [AppRoles.User];
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        AvailableRoles = await users.GetRoleNamesAsync(ct);
        if (!await ValidateAsync(validator, Input, ct))
            return Page();

        var result = await users.CreateAsync(Input, ct);
        return result.IsSuccess
            ? RedirectWithMessage("./Details", "Usuario creado. Se le envió un email para definir su contraseña.", new { id = result.Value })
            : PageWithError(result.Error);
    }
}
