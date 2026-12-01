# Convenciones de interfaz

> **Aplica a:** Todos los perfiles  
> **Propósito:** Cómo se ve y se comporta la interfaz: layout, Bootstrap local, partials, mensajes, fechas, cultura, accesibilidad y JavaScript compatible con la CSP.  
> **Código:** [`Pages/Shared/`](../templates/web/src/KitWeb.Web/Pages/Shared/) · [`wwwroot/`](../templates/web/src/KitWeb.Web/wwwroot/) · [`DisplayTime.cs`](../templates/web/src/KitWeb.Web/Web/Formatting/DisplayTime.cs) · [`WebExtensions.cs`](../templates/web/src/KitWeb.Web/Extensions/WebExtensions.cs)

## Resumen

| Tema | Decisión |
|---|---|
| Framework visual | **Bootstrap 5** en `wwwroot/lib/bootstrap` (local, con su LICENSE). Sin CDN |
| JavaScript | jQuery + jQuery Validation solo para la validación de cliente; el JS propio en `wwwroot/js/*.js`, sin inline |
| Estilos | Clases de Bootstrap + `wwwroot/css/site.css`. Sin `style=""` ni `<style>` |
| Archivos estáticos | `MapStaticAssets()` + `asp-append-version`: fingerprint y caché larga |
| Layout | `Pages/Shared/_Layout.cshtml`: menú, `_LoginPartial` (con seguridad), `_StatusMessage`, pie |
| Idioma | `<html lang="es">`, textos en español. Razor escribe tildes y eñes tal cual (`WebEncoderOptions`) |
| Cultura | **Una sola** para todo el sitio: `Localization:Culture` (por defecto `es-PR`) |
| Fechas | Guardadas en UTC; mostradas en `App:TimeZone` (por defecto `America/Puerto_Rico`) con `DisplayTime` |
| Mensajes de éxito | `RedirectWithMessage` → `_StatusMessage` (banner que se muestra una vez) |
| Errores | Resumen arriba del formulario + mensaje junto a cada campo (`standards/08`) |
| Paginación | Partial `_Pager` con `PagerModel` (conserva los filtros) |

## Layout y partials
| Archivo | Uso |
|---|---|
| `_Layout.cshtml` | Estructura común. Cada entidad agrega su `<li>` al menú (comentario REGISTRO de `kitweb-entity`) |
| `_LoginPartial.cshtml` | Solo con seguridad: usuario, "Administración" (según permisos) y cerrar sesión. Se incluye con `optional="true"` |
| `_StatusMessage.cshtml` | Lee `TempData["StatusMessage"]` |
| `_Pager.cshtml` | `<partial name="_Pager" model="PagerModel.From(Model.Items, Request.Query)" />` |
| `_ValidationScriptsPartial.cshtml` | jQuery Validation; `@section Scripts { <partial name="_ValidationScriptsPartial" /> }` en las páginas con formularios |

## JavaScript sin inline (por la CSP)
- Prohibido: `<script>…</script>` en las vistas, `onclick=""`, `href="javascript:…"`, `eval`.
- Patrón: un archivo en `wwwroot/js/`, incluido en la página con `@section Scripts { <script src="~/js/x.js" asp-append-version="true"></script> }`, que se conecta con `addEventListener` y atributos `data-*`.
- Confirmaciones: `<button data-confirm="¿Eliminar?">` (lo maneja `site.js`).
- Datos para el JS: atributos `data-*` en el HTML (Razor los codifica), nunca variables JS armadas con `@`.
- Interactividad sin recargar (filtros en vivo, modales con formularios): **htmx** o fetch a un handler de la página (`?handler=Algo`, que devuelve un partial), con la librería en `wwwroot/lib`. Registrar la decisión en un ADR.

## Cultura y números
- `Localization:Culture` fija números, fechas y mensajes de FluentValidation para todos los usuarios (sin depender del navegador).
- `es-PR` y `es-MX` usan **punto** decimal; `es-ES`, `es-AR`, `es-CO` usan **coma**. La validación de cliente de jQuery solo entiende el punto: con una cultura de coma, agregar un método de validación propio en `wwwroot/js` o validar solo en el servidor (y quitar `_ValidationScriptsPartial` de esos formularios).
- Montos: `decimal` con `HasPrecision(18, 2)`; mostrarlos con formato (`@item.Total.ToString("C")` o `"N2"`).

## Fechas
- La BD y los services trabajan siempre en UTC (`TimeProvider`). En la vista: `@inject DisplayTime Time` y `@Time.Format(item.CreatedAt)` (formato `"g"` por defecto; `"d"` solo fecha).
- Fechas sin hora (cumpleaños, vencimientos): `DateOnly`, sin conversión de zona.
- Un formulario que pide fecha y hora local (`datetime-local`) la convierte a UTC en el service con la zona del sitio, nunca en la vista.

## Accesibilidad básica
- Cada campo con su `<label asp-for>`; los filtros sin etiqueta visible llevan `aria-label`.
- Enlace "Saltar al contenido" y `<main id="contenido">` (ya en el layout).
- Mensajes con `role="alert"` / `role="status"`; la paginación con `aria-current="page"`.
- Contraste de Bootstrap por defecto; no transmitir información solo con color (los badges llevan texto).
- `autocomplete` correcto en formularios de cuenta (`username`, `current-password`, `new-password`, `one-time-code`).

## Textos
- Títulos y botones cortos y en infinitivo o sustantivo ("Guardar", "Nuevo cliente", "Eliminar").
- Estado vacío explícito en cada listado ("No hay registros.").
- Confirmación antes de borrar y mensaje después ("Registro eliminado.").
- Mensajes de error que digan qué hacer ("Recargue e intente de nuevo."), nunca detalles técnicos.
