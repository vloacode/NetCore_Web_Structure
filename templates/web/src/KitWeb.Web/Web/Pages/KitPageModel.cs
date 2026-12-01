using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using KitWeb.Application.Common.Results;

namespace KitWeb.Web.Pages;

/// <summary>
/// Base de las páginas del kit: traduce <see cref="Result"/> a la respuesta de una página (standards/04).
/// - Éxito en un POST: <see cref="RedirectWithMessage"/> (patrón PRG: recargar no reenvía el formulario).
/// - Error de validación o de negocio: queda en ModelState y se vuelve a mostrar el formulario.
/// - NotFound / Forbidden / Unauthorized: 404, 403 o al login.
/// </summary>
public abstract class KitPageModel : PageModel
{
    /// <summary>Clave de TempData que muestra el partial _StatusMessage del layout.</summary>
    public const string StatusMessageKey = "StatusMessage";

    /// <summary>Prefijo por defecto de los formularios: <c>[BindProperty] public X Input { get; set; }</c>.</summary>
    protected const string InputPrefix = "Input";

    /// <summary>Valida con FluentValidation y copia los errores a ModelState con el prefijo del formulario.</summary>
    protected async Task<bool> ValidateAsync<T>(IValidator<T> validator, T model, CancellationToken ct, string prefix = InputPrefix)
    {
        var result = await validator.ValidateAsync(model, ct);
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.IsNullOrEmpty(prefix) ? error.PropertyName : $"{prefix}.{error.PropertyName}", error.ErrorMessage);
        return result.IsValid && ModelState.IsValid;
    }

    /// <summary>
    /// Para un Result fallido: NotFound → 404, Forbidden → 403, Unauthorized → login;
    /// validación, conflicto o regla de negocio → mensaje en ModelState y se vuelve a pintar la página.
    /// </summary>
    protected IActionResult PageWithError(Error error)
    {
        switch (error.Type)
        {
            case ErrorType.NotFound:
                return NotFound();
            case ErrorType.Forbidden:
                AddError(error);
                return User.Identity?.IsAuthenticated == true ? Page() : Challenge();
            case ErrorType.Unauthorized:
                return Challenge();
            default:
                AddError(error);
                return Page();
        }
    }

    /// <summary>Agrega el error al ModelState: los detalles por campo (Identity, validación) y el mensaje general.</summary>
    protected void AddError(Error error)
    {
        if (error.Details is { Count: > 0 })
        {
            foreach (var (_, messages) in error.Details)
                foreach (var message in messages)
                    ModelState.AddModelError(string.Empty, message);
            return;
        }
        ModelState.AddModelError(string.Empty, error.Message);
    }

    /// <summary>La URL de retorno solo si es local (evita open redirect); si no, la página de inicio.</summary>
    protected string LocalUrlOrHome(string? returnUrl)
        => !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Content("~/");

    /// <summary>Redirige (PRG) y muestra el mensaje en la página destino.</summary>
    protected RedirectToPageResult RedirectWithMessage(string pageName, string message, object? routeValues = null)
    {
        TempData[StatusMessageKey] = message;
        return RedirectToPage(pageName, routeValues);
    }
}
