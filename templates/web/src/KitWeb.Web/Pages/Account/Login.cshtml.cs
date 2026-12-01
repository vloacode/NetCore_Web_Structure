using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Account;

public sealed class LoginModel(IAuthService auth, IValidator<LoginInput> validator) : KitPageModel
{
    [BindProperty] public LoginInput Input { get; set; } = new();
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!await ValidateAsync(validator, Input, ct))
            return Page();

        var result = await auth.LoginAsync(Input, ct);
        if (result.IsFailure)
        {
            AddError(result.Error);   // credenciales, bloqueo o cuenta sin confirmar: se muestra en el formulario
            return Page();
        }

        return result.Value == LoginOutcome.RequiresTwoFactor
            ? RedirectToPage("./LoginWith2fa", new { ReturnUrl, Input.RememberMe })
            : LocalRedirect(LocalUrlOrHome(ReturnUrl));
    }
}
