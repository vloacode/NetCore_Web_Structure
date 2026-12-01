using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Account;

public sealed class ForgotPasswordModel(IAuthService auth, IValidator<EmailInput> validator) : KitPageModel
{
    [BindProperty] public EmailInput Input { get; set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!await ValidateAsync(validator, Input, ct))
            return Page();

        await auth.ForgotPasswordAsync(Input, ct);   // siempre la misma respuesta: no revela si el email existe
        return RedirectToPage("./ForgotPasswordConfirmation");
    }
}
