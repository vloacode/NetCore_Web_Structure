using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Account.Manage;

/// <summary>Muestra la clave TOTP y el enlace otpauth://. Para mostrar un QR, agregar una librería JS local (sin CDN: CSP).</summary>
public sealed class EnableAuthenticatorModel(IAccountService account, IValidator<TwoFactorCodeInput> validator) : KitPageModel
{
    [BindProperty] public TwoFactorCodeInput Input { get; set; } = new();
    public TwoFactorSetupDto Setup { get; private set; } = new(string.Empty, string.Empty);

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
        => await LoadAsync(ct) ?? Page();

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (await LoadAsync(ct) is { } error) return error;
        if (!await ValidateAsync(validator, Input, ct))
            return Page();

        var result = await account.EnableTwoFactorAsync(Input, ct);
        if (result.IsFailure) return PageWithError(result.Error);

        TempData[RecoveryCodesModel.TempDataKey] = string.Join(' ', result.Value.RecoveryCodes);
        return RedirectToPage("./RecoveryCodes");
    }

    private async Task<IActionResult?> LoadAsync(CancellationToken ct)
    {
        var setup = await account.GetAuthenticatorSetupAsync(ct);
        if (setup.IsFailure)
            return setup.Error == AuthErrors.TwoFactorAlreadyEnabled ? RedirectToPage("./TwoFactor") : PageWithError(setup.Error);
        Setup = setup.Value;
        return null;
    }
}
