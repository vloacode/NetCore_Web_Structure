# Índice de standards (.NET Razor Pages)

Los standards son las **reglas** del kit: qué se hace, por qué y qué evitar. El **código** vive en las plantillas `dotnet new`, que son la fuente de verdad y se verifican compilando y probando:
- [`templates/web/`](../templates/web/) → `dotnet new kitweb` (la solución completa según el perfil).
- [`templates/webentity/`](../templates/webentity/) → `dotnet new kitweb-entity` (una entidad de negocio: 3 archivos de lógica + 5 páginas + test).

En un **proyecto** creado con el kit no existe `templates/`: el código equivalente es el del propio proyecto (`src/{Project}.Web/...` con la misma ruta, sin `KitWeb`).

**No se editan por proyecto.** Lo propio de cada proyecto vive en `docs/`. Si un proyecto necesita apartarse de un standard, se registra un ADR en `docs/decisions/`.

Stack fijo: **.NET LTS vigente (hoy 10) · ASP.NET Core Razor Pages · EF Core (Repository + Unit of Work) + SQL Server o PostgreSQL · FluentValidation · Bootstrap 5 local · OpenTelemetry**. Con seguridad, además: **Identity local con cookie + 2FA + permisos**. Sin API, sin MediatR ni AutoMapper.

## Antes de leer
1. Lee el **Perfil del proyecto** en `docs/00-MASTER_CONTEXT.md` y la fase actual en `docs/ai/PROJECT_STATUS.md`.
2. Lee **solo** los archivos que tu fase o tarea necesita (`ai/implementation-phases.md`, `ai/context-packs.md`).
3. Para ver el código de algo, abre el archivo enlazado en el standard; no lo copies a mano: genera con las plantillas.

## Archivos

| Archivo | Tema | Aplica |
|---|---|---|
| `01-solution-architecture.md` | Perfil → opciones de plantilla, crear el proyecto, reglas no negociables, estructura, Program.cs, nombres | Todos |
| `02-persistence.md` | BaseEntity, Repository/Unit of Work, AppDbContext, auditoría, soft delete, concurrencia, transacciones, SQL crudo, migraciones | Todos |
| `03-application-layer.md` | Result/Error, paginación, PredicateBuilder, especificaciones | Todos |
| `04-razor-pages-conventions.md` | PageModel, `KitPageModel`, Result → página, validación, PRG, formularios, paginación, concurrencia | Todos |
| `05-authentication.md` | Identity local con cookie: páginas de cuenta, 2FA, sesiones, reglas | Con seguridad |
| `06-authorization-permissions.md` | Roles, permisos, `HasPermission` en la clase de la página, convenciones de carpetas | Con seguridad |
| `07-entities.md` | `kitweb-entity`: qué genera, cómo adaptarlo, patrones adicionales, DoD por entidad | Todos |
| `08-error-codes.md` | Errores en la interfaz: mensajes de negocio, páginas de estado, trace id, catálogo de códigos | Todos |
| `09-security-baseline.md` | OWASP Top 10, CSP, antiforgery, cookies, Data Protection, secretos | Todos |
| `10-observability.md` | Logging, OpenTelemetry, health checks, trace id | Todos |
| `11-performance.md` | Consultas, índices, caché, compresión | Todos |
| `12-testing.md` | Estrategia, fixture con Testcontainers, tests de páginas con AngleSharp, casos mínimos | Todos |
| `13-deployment.md` | Docker, CI, migraciones, Azure/IIS, checklist de producción | Todos |
| `13a-reverse-proxy-nginx.md` | Nginx delante del sitio: TLS, límites, Forwarded Headers | Solo `Deployment = nginx` |
| `14-coding-standards.md` | Estilo C#, analizadores, formato, Git | Todos |
| `15-ui-conventions.md` | Layout, Bootstrap local, partials, mensajes, fechas, cultura, accesibilidad, JavaScript sin inline | Todos |
| `16-framework-versions.md` | Versiones de .NET, piezas dependientes, migración | Todos |
| `18-lean-code.md` | Código corto, colecciones y memoria. Leer antes de escribir C# | Todos |
| `99-lessons-learned.md` | Errores de implementaciones anteriores y la regla que los evita | Todos |
