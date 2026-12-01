using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Account;

/// <summary>Registro público. Si el sistema no lo necesita, borrar esta página y registrarlo en un ADR (standards/05).</summary>
public sealed class RegisterModel(IAuthService auth, IValidator<RegisterInput> validator) : KitPageModel
{
    [BindProperty] public RegisterInput Input { get; set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!await ValidateAsync(validator, Input, ct))
            return Page();

        var result = await auth.RegisterAsync(Input, ct);
        return result.IsSuccess ? RedirectToPage("./RegisterConfirmation") : PageWithError(result.Error);
    }
}
