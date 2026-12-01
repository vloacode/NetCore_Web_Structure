# Errores en la interfaz y catálogo de códigos

> **Aplica a:** Todos los perfiles  
> **Propósito:** Cómo llega cada error al usuario (formulario, página de estado, página de error), reglas para los códigos y catálogo base.  
> **Código:** [`Result.cs`](../templates/web/src/KitWeb.Web/Application/Common/Results/Result.cs) · [`KitPageModel.cs`](../templates/web/src/KitWeb.Web/Web/Pages/KitPageModel.cs) · [`Error.cshtml`](../templates/web/src/KitWeb.Web/Pages/Error.cshtml) · [`Status.cshtml`](../templates/web/src/KitWeb.Web/Pages/Status.cshtml)

## Dónde ve el usuario cada error

| Origen | Qué ve | Quién lo arma |
|---|---|---|
| FluentValidation (forma del formulario) | Mensaje junto al campo (`asp-validation-for`) | `KitPageModel.ValidateAsync` |
| Conversión del model binding (texto en un número, fecha inválida) | Mensaje junto al campo, en español | `ModelBindingMessageProvider` (`AddWebUi`) |
| `Result` fallido de un service (`Validation`, `Conflict`, `Failure`, `Forbidden`) | Resumen arriba del formulario (`asp-validation-summary="ModelOnly"`) y la misma página | `KitPageModel.PageWithError` |
| `Result` con `NotFound` | Página 404 del sitio | `PageWithError` → `NotFound()` → `/Status/404` |
| `Result` con `Unauthorized` | Login | `PageWithError` → `Challenge()` |
| Sin sesión / sin permiso (`[HasPermission]`) | Login / `/Account/AccessDenied` | Cookie de Identity |
| Ruta inexistente, 405, 429 | Página de estado con el layout | `UseStatusCodePagesWithReExecute("/Status/{0}")` |
| Excepción no controlada | `/Error` con el **trace id** (sin detalle) | `UseExceptionHandler("/Error")` (fuera de Development) |
| POST sin token antiforgery | 400 | Razor Pages |

Éxitos: `RedirectWithMessage` → banner verde una sola vez (`_StatusMessage`).

## Reglas para los códigos
1. Formato: **`{Modulo}.{Motivo}`** en PascalCase y en inglés. Ejemplos: `Invoice.NotFound`, `Invoice.AlreadyPaid`, `Auth.LockedOut`. El código no se muestra: sirve para tests, logs y decisiones en la página (`result.Error == XErrors.Y`).
2. El **mensaje** es lo que ve el usuario: español, claro y accionable ("El registro fue modificado por otro usuario. Recargue e intente de nuevo.").
3. Cada módulo declara sus errores en `{Entity}Errors`; cada uno tiene `ErrorType`, que define cómo lo trata la página.
4. Un error por causa: no usar códigos genéricos (`Invoice.Error`) para casos distintos.
5. Los errores de autenticación son **genéricos a propósito**: no revelan si un email existe o si una contraseña casi coincide.
6. Nunca incluir en el mensaje datos sensibles, SQL, stack traces ni el mensaje de una excepción.
7. Todo código nuevo se agrega a la tabla de errores del módulo en `docs/modules/<módulo>.md`.

## `ErrorType` → respuesta de la página

| `ErrorType` | Respuesta | Cuándo |
|---|---|---|
| `Validation` | Mensaje en el formulario | Datos con forma correcta pero inválidos para el negocio (FK inexistente, fecha fuera de rango) |
| `Unauthorized` | Login | Sesión inválida o vencida |
| `Forbidden` | Mensaje (o login si no hay sesión) | Acción no permitida para este usuario o este estado |
| `NotFound` | 404 | El registro no existe (o no es visible para el usuario) |
| `Conflict` | Mensaje en el formulario | Duplicados, concurrencia, estado incompatible ("ya pagada") |
| `Failure` | Mensaje en el formulario | Regla de negocio que no encaja en las anteriores |

> Si un usuario no debe saber que un registro existe (por ejemplo, datos de otro cliente), devolver **NotFound**, no Forbidden.

## Catálogo base

| Código / respuesta | Origen |
|---|---|
| `{Entity}.NotFound` | Service generado por `kitweb-entity` |
| `{Entity}.Concurrency` | RowVersion distinta o `DbUpdateConcurrencyException` al guardar |
| `{Entity}.CodeAlreadyExists` | Alta con un código de negocio repetido (`--code`) |
| 400 sin página | POST sin token antiforgery o petición mal formada |
| `/Status/404`, `/Status/429`… | Framework (ruta inexistente, rate limiting con `Retry-After`) |
| `/Error` + trace id | Excepción no controlada |

Con seguridad, el catálogo de cuenta (`Auth.*`, `User.*`, `Role.*`) está en `Application/Features/Auth/AuthContracts.cs` y su comportamiento en `standards/05`.

## Plantilla por entidad
```csharp
public static class {Entity}Errors
{
    public static Error NotFound(EntityKey id) => Error.NotFound("{Entity}.NotFound", $"No existe el registro {id}.");
    public static Error CodeAlreadyExists(string code) => Error.Conflict("{Entity}.CodeAlreadyExists", $"Ya existe un registro con código '{code}'.");
    public static readonly Error ConcurrencyConflict =
        Error.Conflict("{Entity}.Concurrency", "El registro fue modificado por otro usuario. Recargue e intente de nuevo.");
    // Reglas de negocio propias: Error.Conflict("{Entity}.<Motivo>", "<mensaje>") o Error.Validation(...)
}
```

## Documentar en el módulo
En `docs/modules/<módulo>.md`, sección "Errores":

| Código | Tipo | Cuándo ocurre |
|---|---|---|
| `{Entity}.NotFound` | NotFound | El id no existe o está eliminado |
| `{Entity}.CodeAlreadyExists` | Conflict | Ya hay otro registro activo con ese código |
