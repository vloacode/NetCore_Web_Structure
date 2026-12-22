using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Account.Manage;

public sealed class TwoFactorModel(IAccountService account, IValidator<PasswordInput> validator) : KitPageModel
{
    [BindProperty] public PasswordInput Input { get; set; } = new();
    public TwoFactorStatusDto Status { get; private set; } = new(false, false, 0);

    public async Task<IActionResult> OnGetAsync(CancellationToken ct) => await LoadAsync(ct) ?? Page();

    public async Task<IActionResult> OnPostDisableAsync(CancellationToken ct)
    {
        if (await LoadAsync(ct) is { } error) return error;
        if (!await ValidateAsync(validator, Input, ct))
            return Page();

        var result = await account.DisableTwoFactorAsync(Input, ct);
        return result.IsSuccess ? RedirectWithMessage("./TwoFactor", "Verificación en dos pasos desactivada.") : PageWithError(result.Error);
    }

    public async Task<IActionResult> OnPostRegenerateCodesAsync(CancellationToken ct)
    {
        if (await LoadAsync(ct) is { } error) return error;
        if (!await ValidateAsync(validator, Input, ct))
            return Page();

        var result = await account.RegenerateRecoveryCodesAsync(Input, ct);
        if (result.IsFailure) return PageWithError(result.Error);

        TempData[RecoveryCodesModel.TempDataKey] = string.Join(' ', result.Value.RecoveryCodes);
        return RedirectToPage("./RecoveryCodes");
    }

    private async Task<IActionResult?> LoadAsync(CancellationToken ct)
    {
        var status = await account.GetTwoFactorStatusAsync(ct);
        if (status.IsFailure) return PageWithError(status.Error);
        Status = status.Value;
        return null;
    }
}
