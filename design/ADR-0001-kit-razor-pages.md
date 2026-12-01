# ADR-0001: Kit para Razor Pages derivado de NetCore_API_Structure

**Estado:** Aceptado (implementado en el kit 1.0.0)
**Fecha:** 2026-11-30
**Decide:** @vloacode

## Contexto
`NetCore_API_Structure` (kit 4.1.0) es un kit para que una IA construya **APIs ASP.NET Core** siempre con la misma arquitectura: plantillas `dotnet new` (`kitapi`, `kit-entity`) como fuente de verdad, `standards/` con las reglas, `ai/` con flujos, roles y fases, adaptadores por herramienta (Claude Code, opencode, Hermes, Cursor, Copilot) y el asistente `dnx NetCoreApiKit`.

Se quiere el mismo kit para **aplicaciones web con Razor Pages**: sin API, la UI habla directo con la base de datos a través de la capa de aplicación del mismo proceso.

## Decisión
Crear `NetCore_Web_Structure` como **kit hermano**: misma filosofía, misma estructura de repositorio y la misma capa de dominio, persistencia y aplicación. Se reemplaza solo la capa de presentación (Controllers → Razor Pages) y la autenticación (JWT → cookies de Identity).

"Conexión directa" significa **sin HTTP de por medio**, no que el `PageModel` use el `DbContext`:

```
PageModel → Service (Result<T>) → IUnitOfWork / IRepository → AppDbContext
```

## Opciones consideradas

### A. PageModel → Service → UoW (recomendada)
| Dimensión | Evaluación |
|---|---|
| Complejidad | Media (la misma del kit API) |
| Reutilización del kit API | Alta: Domain, Persistence, Application, validadores y services casi sin cambios |
| Testabilidad | Alta: services probables sin HTML; PageModels delgados |
| Migración futura a API/Blazor | Fácil: el service ya existe |

**A favor:** reutiliza ~60–70 % del código y casi todas las reglas; la IA aplica los mismos standards; `kit-entity` sigue generando el mismo service.
**En contra:** un poco más de ceremonia que el CRUD scaffolded de Microsoft.

### B. PageModel → DbContext (estilo scaffolding de Visual Studio)
| Dimensión | Evaluación |
|---|---|
| Complejidad | Baja al inicio, alta al crecer |
| Reutilización del kit API | Baja |
| Testabilidad | Baja: lógica dentro del PageModel |

**A favor:** menos archivos.
**En contra:** rompe las reglas de oro del kit (capas, `Result`, especificaciones); la lógica se duplica entre páginas; las IAs tienden a meter consultas sin paginar ni proyectar.

### C. Vertical slice completo (`RootDirectory = "/Features"`, `.cshtml` junto al service)
**A favor:** todo lo de una entidad en una carpeta.
**En contra:** se aparta de la convención de Razor Pages (`Pages/`), confunde al scaffolding y a las IAs, y `_ViewImports`/`_Layout` quedan en rutas poco comunes.

**Elegida: A**, con la UI en `Pages/{Entities}/` y la lógica en `Features/{Entities}/`. `kitweb-entity` genera ambas.

## Qué se reutiliza, qué cambia y qué sale

### Se reutiliza (casi igual)
- `Domain/Common` (BaseEntity, IAuditable, ISoftDelete, `EntityKey`).
- `Infrastructure/Persistence`: AppDbContext, UnitOfWork, Repository, SpecificationEvaluator, interceptor de auditoría, `UtcDateTimeConverter`, `SqlDialect`, configuraciones EF.
- `Application/Common`: `Result`/`Error`, `PagedResult`, `Specification`, `PredicateBuilder`.
- Services y validadores FluentValidation de `kit-entity` (en el kit web, `kitweb-entity`).
- OpenTelemetry, health checks, email (log/SMTP + Mailpit), `AddLocalSettings()`, `Directory.*.props`, Docker.
- Toda la parte de IA: `AGENTS.md`, `CLAUDE.md`, `ai/` (fases, flujos, roles, context packs), `docs/`, adaptadores y `scripts/check-kit.py` / `sync-adapters.py`.
- Del asistente: prerequisitos, Docker/BD, prueba de conexión, inspección de tablas existentes, secretos, migración inicial.

### Cambia
| Pieza | Kit API | Kit Web |
|---|---|---|
| Presentación | `{Entities}Controller` | `Pages/{Entities}/Index, Details, Create, Edit, Delete` (`.cshtml` + `PageModel`) |
| Result → respuesta | `HandleResult` → HTTP + ProblemDetails | `Result` → `Page()` con `ModelState`, `RedirectToPage` (PRG) + TempData, `NotFound()` |
| Validación | `ValidationFilter` automático | Validación explícita en el handler: `validator.ValidateAsync` → `ModelState` (la auto-validación de FluentValidation.AspNetCore está obsoleta) |
| Autenticación | Identity + JWT + refresh tokens | Identity con **cookie**: Login, Logout, Register, 2FA, confirmación de email y reset como páginas propias en `Pages/Account/` (en español, sin el paquete Identity UI) |
| Autorización | `[HasPermission]` por acción | `[HasPermission]` **a nivel de página** (Razor Pages no admite filtros de autorización por handler) + `AuthorizeFolder` en convenciones. Lectura y escritura van en páginas distintas |
| Errores | ProblemDetails (RFC 9457) | `/Error` + `UseStatusCodePagesWithReExecute("/Status/{0}")`; el trace id se muestra en la página |
| Paginación | Query string → JSON | Formulario GET con `[BindProperty(SupportsGet = true)]` + partial `_Pager` |
| Concurrencia | `RowVersion` en el request | `RowVersion` en campo oculto; `DbUpdateConcurrencyException` → mensaje en `ModelState` |
| Seguridad | CORS, API key, headers | **Antiforgery** (automático en Razor Pages), CSP sin scripts inline, cookies `Secure`/`HttpOnly`/`SameSite=Lax`, lockout, rate limiting en login y formularios |
| Data Protection | Recomendado | **Obligatorio** persistir llaves (BD o disco): sin eso, cada reinicio o instancia invalida cookies y antiforgery |
| Estáticos | — | `MapStaticAssets()`, Bootstrap 5 local (LibMan), sin CDN para no abrir la CSP |
| Tests | `WebApplicationFactory` + JSON | `WebApplicationFactory` + **AngleSharp** (leer HTML y el token antiforgery) + tests de services con Testcontainers; Playwright opcional para E2E |
| Analítica | Endpoint + tracker | Tracker en los handlers; sin endpoint público |

### Sale
OpenAPI, Scalar/Swagger UI, CORS, API key, convenciones JSON, refresh tokens, `standards/04-api-conventions.md` y `15-frontend-integration.md` (se reemplazan por `04-razor-pages-conventions.md` y `15-ui-conventions.md`: layout, partials, tag helpers, view components, mensajes flash, accesibilidad básica, htmx opcional).

## Nombres para convivir con el kit API
| Kit API | Kit Web |
|---|---|
| `dotnet new kitapi` | `dotnet new kitweb` |
| `dotnet new kit-entity` | `dotnet new kitweb-entity` |
| `sourceName: KitApi` | `sourceName: KitWeb` |
| `dnx NetCoreApiKit` | `dnx NetCoreWebKit` |

Las dos plantillas pueden estar instaladas a la vez sin chocar.

## Consecuencias
- **Más fácil:** CRUD completo por entidad con una sola plantilla; sin tokens en el cliente; CSRF resuelto por el framework; despliegue de un solo proceso.
- **Más difícil:** tests de UI (HTML en vez de JSON); la CSP y los scripts de validación del cliente requieren cuidado; la cultura (`es`) afecta números y fechas en formularios.
- **Revisar después:** extraer el núcleo común (Domain, Persistence, Application) a un paquete compartido entre los dos kits para no mantenerlo dos veces.

## Plan de construcción
1. Esqueleto del repo del kit: `AGENTS.md`, `CLAUDE.md`, `ai/`, `docs/`, adaptadores (copiados y adaptados del kit API).
2. Plantilla `kitweb`: proyecto Razor Pages con persistencia, layout, `/Error`, health checks, sin seguridad.
3. Perfil con seguridad: Identity con cookie, páginas de cuenta, permisos, seeder, Data Protection.
4. Plantilla `kitweb-entity`: service y contratos (los del kit API) + 5 páginas + tests.
5. Standards nuevos o reescritos: `01`, `04`, `05`, `06`, `09`, `12`, `15`.
6. Asistente `dnx NetCoreWebKit` y scripts de verificación (matriz seguridad × BD × llave).
7. CI del kit, release y publicación en NuGet.

## Notas de la implementación (1.0.0)
- Sin seguridad, las llaves de Data Protection también se guardan en la BD (antiforgery y TempData las usan).
- Sin el paquete Identity UI: las páginas de cuenta son propias (texto en español, CSP, `KitPageModel`).
- Se quitó la analítica de producto del kit de API: queda como sugerencia `web-analytics` del catálogo.
- El QR de 2FA no viene incluido (clave + enlace `otpauth://`); sugerencia `qr-2fa`.
