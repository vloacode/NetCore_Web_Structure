using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace KitWeb.Pages;

/// <summary>Páginas de estado (404, 403, 429…) con el layout del sitio: UseStatusCodePagesWithReExecute("/Status/{0}").</summary>
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public sealed class StatusModel : PageModel
{
    public string Title { get; private set; } = "Error";
    public string Message { get; private set; } = string.Empty;

    public void OnGet(int code) => (Title, Message) = code switch
    {
        404 => ("Página no encontrada", "La página o el registro que buscas no existe o fue eliminado."),
        403 => ("Acceso denegado", "No tienes permiso para ver esta página."),
        429 => ("Demasiadas solicitudes", "Espera un momento e intenta de nuevo."),
        _ => ("Error", "No pudimos completar la solicitud.")
    };

    public void OnPost(int code) => OnGet(code);
}
