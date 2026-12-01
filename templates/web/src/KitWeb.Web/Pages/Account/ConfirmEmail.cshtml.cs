using KitWeb.Application.Features.Auth;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Account;

public sealed class ConfirmEmailModel(IAuthService auth) : KitPageModel
{
    public bool Succeeded { get; private set; }

    public async Task OnGetAsync(string? userId, string? code, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(code))
            return;
        Succeeded = (await auth.ConfirmEmailAsync(userId, code, ct)).IsSuccess;
    }
}
