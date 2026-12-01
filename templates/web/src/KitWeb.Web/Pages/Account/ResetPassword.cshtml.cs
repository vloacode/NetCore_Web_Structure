using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Account;

public sealed class ResetPasswordModel(IAuthService auth, IValidator<ResetPasswordInput> validator) : KitPageModel
{
    [BindProperty] public ResetPasswordInput Input { get; set; } = new();

    public void OnGet(string? email, string? code)
    {
        Input.Email = email ?? string.Empty;
        Input.Code = code ?? string.Empty;
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!await ValidateAsync(validator, Input, ct))
            return Page();

        var result = await auth.ResetPasswordAsync(Input, ct);
        return result.IsSuccess
            ? RedirectWithMessage("./Login", "Tu contraseña fue actualizada. Ya puedes iniciar sesión.")
            : PageWithError(result.Error);
    }
}
