using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Account;

public sealed class LoginWith2faModel(IAuthService auth, IValidator<TwoFactorInput> validator) : KitPageModel
{
    [BindProperty] public TwoFactorInput Input { get; set; } = new();
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }
    [BindProperty(SupportsGet = true)] public bool RememberMe { get; set; }

    public async Task<IActionResult> OnGetAsync()
        => await auth.HasPendingTwoFactorAsync() ? Page() : RedirectToPage("./Login");

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!await ValidateAsync(validator, Input, ct))
            return Page();

        var result = await auth.LoginWithTwoFactorAsync(Input, RememberMe, ct);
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
