# Flujo: razor-page (página nueva o cambio de una página)

## Objetivo
Agregar o modificar una página sobre una entidad existente respetando las convenciones del kit: capas, `Result`, validación explícita, PRG, permisos en la clase, paginación, CSP e interfaz en español.

## Cuándo usarlo
"Agregar una pantalla para activar…", "un resumen de…", "cambiar el filtro del listado", "un botón para aprobar", "exportar a Excel".

## Roles
**backend-developer** · **qa-engineer** (tests) · **security-reviewer** si la página es pública o maneja datos sensibles.

## Archivos a leer
`docs/00-MASTER_CONTEXT.md`, `docs/modules/<módulo>.md`, `standards/03-application-layer.md`, `standards/04-razor-pages-conventions.md`, `standards/08-error-codes.md`, `standards/15-ui-conventions.md` y, con seguridad, `standards/06-authorization-permissions.md`.

## Pasos
1. **Definir la página** y anotarla en la tabla de páginas del módulo:
   - Ruta (`Pages/{Entities}/Approve.cshtml` → `/{Entities}/Approve/{id}`), qué muestra y qué acción ejecuta.
   - Formulario (clase `Input` + validador) y datos que pinta (DTO o `PagedResult<T>`).
   - Permiso `[SEC]` (existente o nuevo): **lectura y escritura en páginas distintas**. Si es una acción de escritura, va en una página con permiso de escritura, no como handler extra de Details.
   - Errores posibles (`{Entity}Errors`) y mensaje de éxito.
2. **Service**: método nuevo que devuelve `Result`/`Result<T>`. Lecturas con spec y proyección; escrituras con `SaveChangesAsync` o `ExecuteInTransactionAsync`.
3. **Spec** nueva si hay filtro u orden distinto (nombre de negocio, orden estable).
4. **Formulario y validador** en `{Entity}Contracts.cs` (propiedades `{ get; set; }`, `WithName` en español).
5. **PageModel** (`: KitPageModel`): `[HasPermission]` en la clase `[SEC]`, `[BindProperty] Input`, `OnGetAsync` que carga y `OnPostAsync` que valida (`ValidateAsync`), llama al service y redirige (`RedirectWithMessage`) o devuelve `PageWithError`. Sin lógica de negocio.
6. **Vista** (`.cshtml`): tag helpers, etiquetas en español, `asp-validation-summary="ModelOnly"`, sin scripts inline ni `style=""`. JS propio en `wwwroot/js` si hace falta.
7. **Enlace** desde donde corresponda (Details, menú) y visible según permiso con `ICurrentUserService.HasPermission`.
8. **Permiso nuevo** `[SEC]`: agregarlo en `Permissions.cs` y en `docs/07`.
9. **Compilar**, arrancar y probar a mano el flujo (GET, POST con error, POST correcto).
10. **Tests** con `HtmlClient`: éxito (redirección), validación, error de negocio, 404 y permisos `[SEC]`.
11. **Documentar** (`docs-sync`).

## Reglas
- GET nunca modifica datos. Toda acción con efecto es un POST con antiforgery (formulario).
- Todo POST exitoso redirige (PRG).
- Toda lista paginada (`PaginationParams`) con orden estable y filtros en formulario GET.
- Nunca enlazar ni pintar entidades EF; nunca recibir campos que el usuario no debe controlar (`CreatedBy`, `IsDeleted`, ids de dueño).
- Descargas (Excel, PDF): handler `OnGetExportAsync` que devuelve `File(...)`, con el permiso de lectura que corresponda y el trabajo pesado en un service.
- Operaciones largas: encolarlas (job) y mostrar el estado; nunca bloquear el request más de `RequestTimeouts:DefaultSeconds`.

## Salida esperada
Página funcionando, enlazada, documentada en el módulo y con tests.

## Definition of Done
- [ ] Página documentada en el módulo.
- [ ] PageModel delgado, service con `Result`, validador y permiso en la clase `[SEC]`.
- [ ] Vista sin inline, textos en español.
- [ ] Build y tests en verde.
- [ ] `docs/03` actualizado con página y test.
