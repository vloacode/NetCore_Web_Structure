using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Account.Manage;

public sealed class ChangePasswordModel(IAccountService account, IValidator<ChangePasswordInput> validator) : KitPageModel
{
    [BindProperty] public ChangePasswordInput Input { get; set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!await ValidateAsync(validator, Input, ct))
            return Page();

        var result = await account.ChangePasswordAsync(Input, ct);
        return result.IsSuccess ? RedirectWithMessage("./ChangePassword", "Contraseña actualizada.") : PageWithError(result.Error);
    }
}
