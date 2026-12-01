using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Account.Manage;

public sealed class IndexModel(IAccountService account, IValidator<ProfileInput> validator) : KitPageModel
{
    [BindProperty] public ProfileInput Input { get; set; } = new();
    public string Email { get; private set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var profile = await account.GetProfileAsync(ct);
        if (profile.IsFailure) return PageWithError(profile.Error);

        Email = profile.Value.Email;
        Input = new ProfileInput { FirstName = profile.Value.FirstName, LastName = profile.Value.LastName, PhoneNumber = profile.Value.PhoneNumber };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!await ValidateAsync(validator, Input, ct))
            return Page();

        var result = await account.UpdateProfileAsync(Input, ct);
        return result.IsSuccess ? RedirectWithMessage("./Index", "Perfil actualizado.") : PageWithError(result.Error);
    }

    public async Task<IActionResult> OnPostSignOutOthersAsync(CancellationToken ct)
    {
        var result = await account.SignOutOtherSessionsAsync(ct);
        return result.IsSuccess ? RedirectWithMessage("./Index", "Se cerraron las demás sesiones.") : PageWithError(result.Error);
    }
}
