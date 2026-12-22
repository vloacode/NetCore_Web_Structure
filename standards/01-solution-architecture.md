# Arquitectura de la solución

> **Aplica a:** Todos los perfiles  
> **Propósito:** Perfiles, reglas no negociables, creación del proyecto con la plantilla, estructura, nombres y arranque (Program.cs).  
> **Código:** [`templates/web/`](../templates/web/) (proyecto) y [`templates/webentity/`](../templates/webentity/) (entidad). Índice: `standards/00-INDEX.md`

## Perfil del proyecto → opciones de la plantilla

El **perfil** está en `docs/00-MASTER_CONTEXT.md`. Cada campo se traduce en una opción de `dotnet new kitweb`:

| Perfil | Opción | Qué cambia |
|---|---|---|
| `Security = enabled / disabled` | `--security true/false` | Identity local con cookie + 2FA + roles y permisos + páginas de cuenta y administración (`standards/05`, `06`) o sitio público sin usuarios |
| `Database = sqlserver / postgresql` | `--database sqlserver/postgresql` | Proveedor EF Core; en PostgreSQL, `snake_case` (las tablas de Identity conservan `AspNet*`) y búsquedas con `ILike` |
| `PrimaryKey = Guid / int / long` | `--key guid/int/long` | Tipo de la llave de **todas** las tablas (usuarios, roles, entidades) y de sus FK. Queda como alias global `EntityKey` en `Directory.Build.props` (`standards/02`). Cambiarlo después exige reescribir todas las llaves: se decide al crear |
| `Email = log / smtp` | `--email log/smtp` | Emails al log (desarrollo) o SMTP real con MailKit + Mailpit en `docker-compose` (`standards/09`) |
| `TargetFramework` | `--framework net10.0` | Versión de .NET (`standards/16`) |

En el código de la plantilla, las variantes se escriben con `#if (security)` en C# y `@*#if (security)*@ … @*#endif*@` en Razor. El proyecto generado ya no las contiene: solo queda lo del perfil.

**Campos del perfil que la plantilla no cubre** (vienen con su valor por defecto): `TwoFactor = enabled`, `PublicRegistration = enabled`, `SoftDelete = enabled`, `Culture = es-PR`, `TimeZone = America/Puerto_Rico`. Otro valor se ajusta después de generar (por ejemplo, borrar `Pages/Account/Register*` o cambiar `Localization:Culture` y `App:TimeZone`) y se registra en un ADR si cambia una regla.

## Crear el proyecto
**Recomendado: el asistente.** Pregunta paso a paso y deja todo listo: proyecto, guía para IA, base (Docker, local o servidor, con prueba de conexión), secretos en el destino elegido (user-secrets, variables de entorno o `appsettings.Development.local.json`), build y migración inicial.
```bash
dnx NetCoreWebKit                                                   # interactivo
dnx NetCoreWebKit -- --name {Project} --security --database postgresql --email smtp --db-location docker --yes   # sin preguntas (IA/CI)
```

**Manual (avanzado)**, con las plantillas directamente:
```bash
dotnet new install ./templates/web            # una vez por máquina (desde la raíz del kit)
dotnet new install ./templates/webentity
dotnet new kitweb -n {Project} --security true --database postgresql --key guid
cd {Project}
dotnet user-secrets set "Seed:AdminPassword" "<contraseña fuerte>" --project src/{Project}.Web       # con seguridad
dotnet user-secrets set "Smtp:Password" "<clave del servidor SMTP>" --project src/{Project}.Web      # con --email smtp (producción)
dotnet format {Project}.slnx && dotnet build                       # ordena usings y restaura paquetes (necesario antes de dotnet ef)
dotnet ef migrations add InitialCreate -p src/{Project}.Web -o Infrastructure/Persistence/Migrations
dotnet test                                                       # Testcontainers: requiere Docker en ejecución
```

**Dónde vive la configuración** (el último gana): `appsettings.json` → `appsettings.{Env}.json` → `appsettings.{Env}.local.json` (no se sube a git; lo carga `AddLocalSettings()`) → user-secrets → variables de entorno. Los secretos nunca van en `appsettings.json`.

La plantilla trae fijadas versiones verificadas en `Directory.Packages.props`. Si hay acceso web, revisar en nuget.org si hay parches más nuevos de la misma versión mayor (`standards/16`).

## Reglas no negociables
1. **PageModel → Services → IUnitOfWork/IRepository → DbContext.** Una página nunca toca `DbContext` ni repositorios (lo comprueba `ArchitectureTests`). Sin MediatR: la página llama directamente al service. "Conexión directa" = sin HTTP, no sin capas.
2. Los **services** reciben `IUnitOfWork` y obtienen repositorios con `uow.Repository<T>()`. `Repository<T>` **no se registra** en DI.
3. `IRepository<T>` **nunca** llama `SaveChanges`. Persistir es tarea del service (`uow.SaveChangesAsync`) o de `uow.ExecuteInTransactionAsync`.
4. Todo método de service devuelve **`Result` / `Result<T>`**. Nunca `null`, nunca excepciones para flujo de negocio. Los errores se declaran en `{Entity}Errors`; la página los traduce con `KitPageModel` (`standards/04`).
5. **Nunca enlazar ni pintar entidades EF.** Los formularios usan `Create{Entity}Request` / `Update{Entity}Request` (`[BindProperty] Input`) y la vista recibe `{Entity}Dto`.
6. Lecturas: **proyección** (`Expression<Func<T, TDto>>`) con `ListAsync` / `PagedListAsync` / `FirstOrDefaultAsync(spec, selector)`.
7. Consultas con filtro, orden o paginación: **una `Specification<T>` con nombre de negocio**. Paginar sin `OrderBy` está prohibido (el evaluador lanza excepción).
8. **Auditoría y concurrencia automáticas** con `AuditableEntityInterceptor`. Ningún service asigna `CreatedBy/At`, `UpdatedBy/At` ni `RowVersion`, salvo en `ExecuteUpdateAsync` (no pasa por el interceptor).
9. `Remove()` sobre una entidad `ISoftDelete` es soft delete. El filtro global oculta los borrados.
10. Escrituras de varios pasos: `uow.ExecuteInTransactionAsync(...)`, que solo hace commit si el `Result` es exitoso. **Nada de efectos externos (emails, HTTP) dentro de la transacción.**
11. Todo método async y todo handler recibe y propaga **`CancellationToken`**.
12. Validación de entrada con **FluentValidation**, explícita en el handler (`ValidateAsync`). Todo POST exitoso **redirige** (PRG).
13. Con seguridad: autorización por **permisos** (`[HasPermission(...)]` en la clase del PageModel), no por nombres de rol.
14. Fechas en **UTC** con `TimeProvider`, nunca `DateTime.Now`. La vista las muestra en la zona del sitio con `DisplayTime`.
15. SQL crudo solo parametrizado: `FromSqlInterpolated` / `SqlQuery<T>($"...")`. **Nunca concatenar strings.**
16. Vistas sin scripts inline, `style=""` ni CDN: la CSP estricta los bloquea (`standards/09`, `15`).
17. Secretos (cadena de conexión de producción, password del admin, SMTP) en **user-secrets** o variables de entorno, nunca en `appsettings.json`.

## Estructura (un proyecto web, carpetas por responsabilidad)
```
{Project}/
├── {Project}.slnx, Directory.Build.props, Directory.Packages.props, .editorconfig, global.json
├── Dockerfile, docker-compose.yml
├── src/{Project}.Web/
│   ├── Program.cs                 ← índice del arranque: servicios por área + pipeline HTTP
│   ├── Extensions/                ← AddPersistence, AddSecurity, AddApplication, AddWebUi, AddObservability
│   ├── Features/{Entities}/       ← lógica de UNA entidad: entidad, contratos, service (standards/07)
│   ├── Pages/                     ← Razor Pages: {Entities}/ (5 páginas por entidad), Account/ y Admin/ (con seguridad), Shared/
│   ├── Domain/Common/             ← BaseEntity, IAuditable, ISoftDelete
│   ├── Application/               ← Result, paginación, Specification, lookups, abstracciones; Auth (módulo del kit)
│   ├── Infrastructure/            ← AppDbContext, UnitOfWork, Repository, interceptor, Identity, email
│   ├── Web/                       ← KitPageModel, PagerModel, DisplayTime, middleware, autorización
│   └── wwwroot/                   ← css/site.css, js/site.js, lib/ (Bootstrap 5, jQuery y validación, locales)
└── tests/{Project}.IntegrationTests/   ← xUnit v3 + Testcontainers (motor real) + Respawn + AngleSharp
```
**Regla:** lo de negocio va en `Features/` y `Pages/{Entities}/`; las demás carpetas son la base del kit y casi no se tocan.

**Dirección de dependencias:** `Domain` ← `Application` ← `Infrastructure` ← `Web/`, `Pages/` y `Extensions/`. `Domain` no conoce EF Core ni ASP.NET Core; `Application` define interfaces y no sabe quién las implementa; `Infrastructure` no conoce la capa web. Un tipo que necesitan dos capas va en la de más adentro. `Features/` agrupa por entidad: el service solo usa `Application`; la configuración EF de la entidad es la excepción y puede usar `Infrastructure/Persistence`. Lo comprueba `LayerDependencyTests`. Por qué se combinan estos patrones: `README.md` del kit.

> **Variante multi-proyecto** (solo si el usuario la pide, con ADR): `{Project}.Domain`, `.Application`, `.Infrastructure` y `.Web`. El código es el mismo; cambian las referencias entre proyectos. Útil si más adelante se agrega una API que comparta los services.

## Arranque: `Program.cs` + `Extensions/`
`Program.cs` se lee de arriba abajo como un índice:
1. **Servicios**, una línea por área: `AddPersistence` (EF, UoW, Data Protection) → `AddSecurity` (con seguridad) → `AddApplication` → `AddWebUi` (Razor Pages, convenciones de autorización, antiforgery, cultura, rate limiting) → `AddObservability`. Cada método vive en `Extensions/{Área}Extensions.cs`.
2. **Pipeline HTTP** (el orden importa): Forwarded Headers (si `ReverseProxy:Enabled`) → página de excepciones (Development) o `/Error` + HSTS → páginas de estado (`/Status/{code}`) → `X-Trace-Id` → headers de seguridad (CSP) → HTTPS → cultura → routing → autenticación → rate limiting → autorización → timeouts → archivos estáticos (`MapStaticAssets`) → Razor Pages → health checks.
3. **Arranque**: migraciones si `Database:ApplyMigrationsOnStartup` (solo desarrollo y tests) y, con seguridad, el seeder de roles/admin.

- **Registro automático:** `AddApplication()` registra como scoped cada clase `*Service` de `Features/` que implemente `I*Service`. Una entidad nueva **no toca** `Program.cs` ni `Extensions/`.
- Algo nuevo y transversal (caché, colas, un cliente HTTP externo) se agrega como método en el `Extensions/` del área o en un archivo nuevo `Extensions/{Área}Extensions.cs`, y una línea en `Program.cs`.
- `appsettings.json` sin secretos. `appsettings.Development.json` activa `Database:ApplyMigrationsOnStartup`.

→ Código: [`Program.cs`](../templates/web/src/KitWeb.Web/Program.cs) · [`Extensions/`](../templates/web/src/KitWeb.Web/Extensions/) · [`appsettings.json`](../templates/web/src/KitWeb.Web/appsettings.json)

## Convenciones de nombres

| Elemento | Nombre |
|---|---|
| Carpeta / namespace de la lógica | `Features/{Entities}/` → `{Project}.Features.{Entities}` |
| Carpeta / namespace de las páginas | `Pages/{Entities}/` → `{Project}.Pages.{Entities}`; ruta `/{Entities}`, `/{Entities}/Details/{id}`… |
| Entidad + configuración EF | `{Entity}`, `{Entity}Configuration` (en `{Entity}.cs`) |
| DTO, formularios, filtro | `{Entity}Dto`, `Create{Entity}Request`, `Update{Entity}Request`, `{Entity}Filter` |
| Errores, mapeo, validadores | `{Entity}Errors`, `{Entity}Mappings`, `Create{Entity}RequestValidator` (en `{Entity}Contracts.cs`) |
| Service y especificaciones | `I{Entity}Service`, `{Entity}Service`, `{Entity}ByIdSpec`, `{Entities}ByFilterSpec`, `{Entity}OptionsSpec` (en `{Entity}Service.cs`) |
| PageModel | `IndexModel`, `DetailsModel`, `CreateModel`, `EditModel`, `DeleteModel` (uno por página) |
| Permisos (con seguridad) | `Permissions.{Entities}.Read/Write/Delete` → `"{entities}.read"` |

Marcadores en los standards y docs: `{Project}`, `{Entity}`, `{Entities}`, `{entity}`/`{entities}` (minúsculas), `{Parent}`. `Name` y `Code` son campos **representativos**: se reemplazan por los reales. Las rutas usan `{id}` sin restricción de tipo: el binding a `EntityKey` ya valida el formato.
