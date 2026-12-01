using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Account;

public sealed class ResendEmailConfirmationModel(IAuthService auth, IValidator<EmailInput> validator) : KitPageModel
{
    [BindProperty] public EmailInput Input { get; set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!await ValidateAsync(validator, Input, ct))
            return Page();

        await auth.ResendConfirmationAsync(Input, ct);   // siempre la misma respuesta: no revela si el email existe
        return RedirectWithMessage("./Login", "Si el email está registrado y sin confirmar, te enviamos un enlace nuevo.");
    }
}
