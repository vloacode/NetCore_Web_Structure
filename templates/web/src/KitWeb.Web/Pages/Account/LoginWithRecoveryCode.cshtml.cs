using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Account;

public sealed class LoginWithRecoveryCodeModel(IAuthService auth, IValidator<RecoveryCodeInput> validator) : KitPageModel
{
    [BindProperty] public RecoveryCodeInput Input { get; set; } = new();
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

    public async Task<IActionResult> OnGetAsync()
        => await auth.HasPendingTwoFactorAsync() ? Page() : RedirectToPage("./Login");

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!await ValidateAsync(validator, Input, ct))
            return Page();

        var result = await auth.LoginWithRecoveryCodeAsync(Input, ct);
        if (result.IsFailure)
        {
            if (result.Error == AuthErrors.TwoFactorSessionExpired)
                return RedirectWithMessage("./Login", result.Error.Message);
            AddError(result.Error);
            return Page();
        }
        return LocalRedirect(LocalUrlOrHome(ReturnUrl));
    }
}
