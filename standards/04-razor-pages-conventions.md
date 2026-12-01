# Convenciones de Razor Pages

> **Aplica a:** Todos los perfiles  
> **Propósito:** Cómo se escribe una página: PageModel delgado, `Result` → respuesta, validación, PRG, formularios, listados y concurrencia.  
> **Código:** [`Web/Pages/KitPageModel.cs`](../templates/web/src/KitWeb.Web/Web/Pages/KitPageModel.cs) · [`Web/Pages/PagerModel.cs`](../templates/web/src/KitWeb.Web/Web/Pages/PagerModel.cs) · [`Pages/`](../templates/web/src/KitWeb.Web/Pages/) · páginas de una entidad: [`templates/webentity/src/KitWeb.Web/Pages/KitEntities/`](../templates/webentity/src/KitWeb.Web/Pages/KitEntities/)

## La cadena
```
Pages/{Entities}/Edit.cshtml(.cs) → I{Entity}Service → IUnitOfWork / IRepository → AppDbContext
```
- El **PageModel** enlaza el formulario, valida, llama **un** service y decide la respuesta. Nada de consultas, reglas de negocio ni `DbContext` (lo comprueba `ArchitectureTests`).
- La **vista** (`.cshtml`) solo pinta: sin consultas, sin lógica, sin `@inject` de services de negocio. Para mostrar u ocultar botones por permiso sí puede inyectar `ICurrentUserService`.
- UI en `Pages/{Entities}/` (convención de Razor Pages); lógica en `Features/{Entities}/`. `kitweb-entity` genera las dos.

## `KitPageModel`: la base de todas las páginas
| Miembro | Para qué |
|---|---|
| `ValidateAsync(validator, Input, ct)` | Corre FluentValidation y copia los errores a `ModelState` con el prefijo `Input.` (la auto-validación de FluentValidation.AspNetCore está obsoleta: se valida explícito) |
| `PageWithError(error)` | `Result` fallido → `NotFound` (404), `Unauthorized` (login), `Forbidden`/validación/conflicto (mensaje en `ModelState` y la misma página) |
| `AddError(error)` | Solo agrega el mensaje (y los detalles de Identity) al `ModelState` |
| `RedirectWithMessage(page, msg, route)` | PRG: redirige y deja el mensaje en `TempData` (lo pinta `_StatusMessage` en el layout) |
| `LocalUrlOrHome(returnUrl)` | `returnUrl` solo si es local (evita open redirect) |

## Un handler típico
```csharp
[HasPermission(Permissions.Invoices.Write)]          // en la CLASE, nunca en OnPost (standards/06)
public sealed class EditModel(IInvoiceService service, IValidator<UpdateInvoiceRequest> validator) : KitPageModel
{
    [BindProperty] public UpdateInvoiceRequest Input { get; set; } = new();

    public async Task<IActionResult> OnPostAsync(EntityKey id, CancellationToken ct)
    {
        if (!await ValidateAsync(validator, Input, ct)) return Page();        // 1. forma
        var result = await service.UpdateAsync(id, Input, ct);                 // 2. negocio
        return result.IsSuccess
            ? RedirectWithMessage("./Details", "Cambios guardados.", new { id }) // 3. PRG
            : PageWithError(result.Error);
    }
}
```

## Reglas
1. **Todo POST exitoso redirige** (`RedirectToPage`/`RedirectWithMessage`): recargar no reenvía el formulario. Solo un POST con errores devuelve `Page()`.
2. Un formulario = una clase `Input` con propiedades `{ get; set; }` (`[BindProperty]`). Nunca `[BindProperty]` sobre una entidad EF ni sobre todo el PageModel (`[BindProperties]`): overposting.
3. Los datos que la página necesita para volver a pintarse tras un error (listas desplegables, nombre del registro) se cargan también en el POST, antes de validar.
4. `CancellationToken ct` en todo handler async. Rutas con `@page "{id}"` sin restricción de tipo: el binding a `EntityKey` ya valida.
5. Handlers con nombre para acciones de la misma página: `asp-page-handler="Lock"` → `OnPostLockAsync`. Todos heredan el permiso de la clase.
6. MVC no agrega `[Required]` implícito a los `string` no nullables (`SuppressImplicitRequiredAttributeForNonNullableReferenceTypes`): la obligatoriedad la decide el validador. Los errores de conversión (texto en un número) salen en español.
7. Antiforgery es automático en todo `<form method="post">` con tag helpers. No usar `[IgnoreAntiforgeryToken]` salvo en `/Error` y `/Status` (se re-ejecutan para cualquier método).

## Listados (Index)
- Filtros en un **formulario GET** enlazado con `[BindProperty(SupportsGet = true)] public {Entity}Filter Filter`: la URL se comparte y el botón atrás funciona.
- El service devuelve `PagedResult<T>`; el partial `_Pager` arma los enlaces conservando los filtros: `<partial name="_Pager" model="PagerModel.From(Model.Items, Request.Query)" />`.
- Estado vacío explícito ("No hay registros") y orden estable (la spec siempre desempata por `Id`).

## Formularios de alta y edición
- Etiquetas en español en la vista (`<label asp-for="Input.Name">Nombre</label>`); el nombre del campo en los mensajes, con `WithName("Nombre")` en el validador.
- `<div asp-validation-summary="ModelOnly">` para los errores de negocio y `<span asp-validation-for>` por campo.
- Listas desplegables de un padre: el service del padre expone `GetOptionsAsync` (máximo 500, por nombre). Con más registros, cambiar el `<select>` por un buscador.
- **Concurrencia optimista**: Edit lleva `<input asp-for="Input.RowVersion" type="hidden" />`. Si otro usuario guardó antes, el service devuelve `{Entity}Errors.ConcurrencyConflict` (también si salta `DbUpdateConcurrencyException`) y la página lo muestra sin perder lo escrito.
- Eliminar siempre en una página propia (`Delete`) con confirmación y POST; en otros botones destructivos, `data-confirm="¿…?"` (lo maneja `site.js`, sin `onclick`).

## Páginas de estado y errores
- 404/403/429… re-ejecutan `/Status/{code}` con el layout del sitio. Excepciones no controladas → `/Error` con el trace id (fuera de Development). Detalle: `standards/08`.
