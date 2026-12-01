using Microsoft.AspNetCore.Mvc;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Account;

/// <summary>Cerrar sesión es un POST con antiforgery: un enlace o una imagen de otro sitio no puede desloguear al usuario.</summary>
public sealed class LogoutModel(IAuthService auth) : KitPageModel
{
    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await auth.LogoutAsync();
        return RedirectWithMessage("/Index", "Sesión cerrada.");
    }
}
