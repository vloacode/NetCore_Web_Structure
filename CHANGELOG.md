# Changelog del kit

Formato basado en [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/). El kit usa versionado semántico:
- **MAJOR**: cambio incompatible en standards o plantillas (los proyectos deben migrar código).
- **MINOR**: standards, flujos, roles u opciones nuevas compatibles.
- **PATCH**: correcciones de texto o de ejemplos.

## [1.2.0] - 2026-12-22
### Añadido
- **`docs/sources.md`**: tus propias fuentes (páginas, blogs, canales y videos). La IA las revisa cuando el tema coincide, las contrasta con la documentación oficial y no cambia reglas sin tu aprobación.
- **`standards/18-lean-code.md`**: código corto y sin memoria desperdiciada, con ejemplos, qué colección usar y mediciones en .NET 10. La IA lo lee antes de escribir C#.
- **20 reglas del compilador** como errores en Release (`.editorconfig`): `Count() > 0`, doble búsqueda en diccionarios, enumeraciones repetidas, código async que bloquea… y un límite de 10 caminos por método en el código del negocio.
- `standards/11`: paginación por clave para tablas grandes, y cuándo cambiar el modo del garbage collector.

## [1.1.0] - 2026-12-22
### Seguridad
- **Arranque seguro**: fuera de Development/Testing no arranca con `AllowedHosts` abierto ni, con seguridad, con emails al log o llaves de Data Protection sin cifrar (`DataProtection:Certificate*`).
- **Administradores con 2FA obligatoria** (`Security:RequireAdminTwoFactor`; desactivada en Development).
- **El login y el registro ya no delatan si un email existe**: cuenta bloqueada y email inexistente responden igual, con el mismo trabajo; la contraseña débil se rechaza antes de buscar el email; los emails salen por una cola en segundo plano. Además, esas respuestas duran al menos 500 ms, para que el tiempo tampoco lo delate. El dueño recibe un aviso cuando su cuenta se bloquea.
- **Regenerar los códigos de recuperación pide la contraseña** y avisa por email.
- **Un usuario bloqueado por un administrador ya no puede desbloquearse** restableciendo su contraseña.
- **CI generada**: búsqueda de secretos (gitleaks), CodeQL y todas las reglas de seguridad del compilador (`AnalysisModeSecurity`).

### Corregido
- El login y demás formularios sensibles usan ventana deslizante: con la fija se podían hacer casi el doble de intentos en el cambio de minuto.
- El rate limiting por IP agrupa IPv6 por bloque /64 (`ClientIpPartition`): rotar direcciones del mismo bloque ya no evita el límite.
- Solo los archivos reales de `wwwroot` quedan fuera del límite global: antes, cualquier ruta terminada en una extensión lo evitaba.
- `Retry-After` se redondea hacia arriba (antes podía salir 0).
- Una página 404 contaba dos veces en el límite global.

### Cambios al actualizar un proyecto
- Producción exige `AllowedHosts` y, con seguridad, el certificado de `DataProtection:*` y un envío de emails real.

### Arquitectura
- **`LayerDependencyTests`**: comprueba la dirección entre capas, el SQL parametrizado y el uso de `TimeProvider`. `ArchitectureTests` suma tres reglas: services sin `DbContext`, con `CancellationToken` y sin entidades en sus contratos.
- `Application` ya no depende de ASP.NET Identity ni `Infrastructure` de la capa web. `Error.FromIdentity(errores)` pasa a ser `errores.ToError()` en `Infrastructure/Identity`.
- El README explica cómo se combinan Repository, Onion y features.

### Añadido
- `SecurityHardeningTests` y `RateLimitingTests` en los proyectos generados.

## [1.0.1] - 2026-12-10
### Corregido
- Paquetes de Microsoft a 10.0.16: la 10.0.15 de `Microsoft.AspNetCore.Identity.EntityFrameworkCore` tiene una vulnerabilidad publicada (GHSA-47j5-f64q-w7xc) y, con los warnings como errores, los proyectos nuevos con seguridad no compilaban.

## [1.0.0] - 2026-11-30
Primera versión. Kit hermano de [NetCore_API_Structure](https://github.com/vloacode/NetCore_API_Structure) 4.1.0 para **aplicaciones web ASP.NET Core Razor Pages** sin API: las páginas llaman a los services del mismo proceso (`PageModel → Service → UoW → DbContext`). Decisión y alternativas: `design/ADR-0001-kit-razor-pages.md`.

### Añadido
- **Plantilla `dotnet new kitweb`** (.NET 10) con `--security`, `--database sqlserver|postgresql`, `--key guid|int|long`, `--email log|smtp` y `--framework`:
  - Base común con el kit de API: Repository + Unit of Work + Specification, `Result<T>`, auditoría, soft delete, concurrencia optimista, `EntityKey`, `AddLocalSettings()`, OpenTelemetry, health checks, Docker y CI.
  - `KitPageModel` (`ValidateAsync`, `PageWithError`, `RedirectWithMessage`, `LocalUrlOrHome`), `PagerModel` + `_Pager`, `DisplayTime` (UTC → `App:TimeZone`), `_StatusMessage`, `/Error` con trace id y `/Status/{code}`.
  - CSP estricta (`script-src 'self'`, sin inline ni CDN), Bootstrap 5.3.3 y jQuery 3.7.1 locales con sus licencias, `MapStaticAssets`, antiforgery `__Host-` y llaves de Data Protection en la BD en **todos** los perfiles.
  - Cultura fija (`Localization:Culture`, `es-PR` por defecto), tildes sin codificar en Razor, mensajes del model binding en español y sin `[Required]` implícito (valida FluentValidation).
  - Rate limiting por usuario o IP (sin contar archivos estáticos) y estricto en los POST de los formularios de cuenta.
- **Perfil con seguridad**: Identity local con cookie (`__Host-`, `Secure`, `HttpOnly`, 8 h deslizantes, revalidación del security stamp cada 5 min), `AppSignInManager` (usuarios desactivados), `AuthorizeFolder("/")` con anónimo explícito, `[HasPermission]` en la clase de la página, páginas propias en español:
  - `Account/`: Login (con lockout y `returnUrl` local), 2FA y códigos de recuperación, Logout por POST, Register, confirmación y reenvío, recuperación de contraseña, cambio de email, AccessDenied.
  - `Account/Manage/`: perfil, email, contraseña, cerrar las demás sesiones, activar/desactivar 2FA (clave + enlace `otpauth://`), códigos de recuperación.
  - `Admin/`: usuarios (filtros, alta con email para definir contraseña, roles, bloquear, desactivar, enviar reset, cerrar sesiones), roles y permisos, bitácora de seguridad.
  - Enlaces de email con `App:BaseUrl` (nunca con el Host del request).
- **Plantilla `dotnet new kitweb-entity`**: `Features/{Entities}/` (entidad + configuración, contratos y validadores, service + specs, `GetOptionsAsync` para combos) y `Pages/{Entities}/` (Index con búsqueda y paginación, Details, Create, Edit con `RowVersion` oculta, Delete con confirmación), con permisos por página, `--code`, `--active` y `--parent` (lista desplegable del padre).
- **Tests generados**: `WebFactory` (Testcontainers, Respawn, cliente HTTPS sin redirecciones, `CapturingEmailSender`), `HtmlClient` (formularios reales con su token antiforgery vía AngleSharp), `HealthTests`, `ArchitectureTests` (páginas sin `DbContext`, sin autorización en handlers, permiso en cada página), `AccountTests`, `AdminTests`, `SecurityAuditTests` y `{Entities}PagesTests` por entidad.
- **Standards** reescritos para Razor Pages: `04-razor-pages-conventions`, `05-authentication`, `06-authorization-permissions`, `08-error-codes`, `09-security-baseline` (OWASP Top 10, CSP, antiforgery, cookies), `12-testing`, `15-ui-conventions`; el resto adaptado.
- **Flujo `razor-page`** (reemplaza a `api-endpoint`) y flujos, roles, context packs, catálogo de sugerencias (`htmx`, `qr-2fa`, `charts`, `companion-api`, `web-analytics`…) y plantillas de `docs/` adaptados.
- **Asistente `dnx NetCoreWebKit`** (`tools/NetCoreWebKit`): mismas capacidades que el del kit de API (Docker, servidor, bases existentes sin borrar datos, destinos de secretos) para el sitio web.
- `scripts/verify/verify-template.py`: matriz perfil × motor × llave con 4 entidades, migración, format, Release, `--run-tests` y pruebas de humo HTTP.
- `Cookies:AllowHttp` (solo Development) para probar con `docker compose` por HTTP sin certificado; fuera de Development el sitio no arranca.
- `docker-compose.yml`: healthcheck de la base y el sitio espera a que esté lista (`service_healthy`) y se reinicia solo; antes, el primer `docker compose up` fallaba mientras el motor inicializaba.
- El asistente fija el ancho de la consola cuando la salida está redirigida (CI, logs, IA), para no recortar los mensajes.
- `.env.example` en los proyectos generados (variables de `docker-compose.yml`); el comando de migración completo (`-p … -o Infrastructure/Persistence/Migrations`) en el comentario REGISTRO y en el mensaje de `kitweb-entity`; README con los pasos completos por consola.
- `project-init` desde un clon del kit: usa `dotnet run --project tools/NetCoreWebKit` (o `dnx` si está publicado), quita los archivos que solo sirven al kit (`tools/`, `templates/`, `design/`, `MAINTAINING.md`, workflows de publicación) y reemplaza el README. `AGENTS.md` distingue kit y proyecto por lo que pide el usuario.
- `ai/tools-setup.md` y README: `/project-init` en Claude Code, GitHub Copilot, Grok Build, opencode y Hermes Agent, `$project-init` en Codex, y `git init` si se descargó como ZIP.
- Licencia **AGPL-3.0**.

### Quitado respecto al kit de API
OpenAPI, Scalar/Swagger UI, CORS, API key, JWT y refresh tokens, ProblemDetails, analítica de producto (`--analytics`) y la verificación con Nginx real (el standard `13a` se mantiene).
