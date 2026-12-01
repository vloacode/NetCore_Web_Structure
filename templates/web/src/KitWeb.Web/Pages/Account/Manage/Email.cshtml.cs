using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Account.Manage;

public sealed class EmailModel(IAccountService account, IValidator<ChangeEmailInput> validator) : KitPageModel
{
    [BindProperty] public ChangeEmailInput Input { get; set; } = new();
    public string CurrentEmail { get; private set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(CancellationToken ct) => await LoadAsync(ct) ?? Page();

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (await LoadAsync(ct) is { } error) return error;
        if (!await ValidateAsync(validator, Input, ct))
            return Page();

        var result = await account.RequestEmailChangeAsync(Input, ct);
        return result.IsSuccess
            ? RedirectWithMessage("./Email", "Te enviamos un enlace al nuevo email. El cambio se aplica al abrirlo.")
            : PageWithError(result.Error);
    }

    private async Task<IActionResult?> LoadAsync(CancellationToken ct)
    {
        var profile = await account.GetProfileAsync(ct);
        if (profile.IsFailure) return PageWithError(profile.Error);
        CurrentEmail = profile.Value.Email;
        return null;
    }
}
