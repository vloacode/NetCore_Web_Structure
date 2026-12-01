using KitWeb.Application.Features.Auth;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Account;

public sealed class ConfirmEmailChangeModel(IAuthService auth) : KitPageModel
{
    public bool Succeeded { get; private set; }

    public async Task OnGetAsync(string? userId, string? email, string? code, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(code))
            return;
        Succeeded = (await auth.ConfirmEmailChangeAsync(userId, email, code, ct)).IsSuccess;
    }
}
