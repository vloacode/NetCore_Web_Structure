# AGENTS.md — Instrucciones para cualquier IA

Este repositorio usa el kit **NetCore_Web_Structure**: una guía para construir **aplicaciones web ASP.NET Core con Razor Pages (ecosistema Microsoft .NET, versión LTS vigente; hoy .NET 10)** siempre de la misma forma. Sin API: las páginas llaman a los services del mismo proceso.
Este archivo es la **entrada universal**. Lo leen Claude Code, Cursor, Copilot, Codex y modelos locales. Síguelo antes de hacer cualquier cosa.

## 1. Orden de lectura obligatorio
1. Este archivo completo.
2. `docs/00-MASTER_CONTEXT.md`: resumen del proyecto y **Perfil del proyecto**. Si todavía contiene marcadores `{{...}}`, el proyecto no se ha inicializado: ejecuta el flujo `ai/workflows/project-init.md`.
3. `docs/ai/PROJECT_STATUS.md`: **fase actual** del plan y siguiente paso (`ai/implementation-phases.md`).
4. `ai/context-packs.md`: qué archivos mínimos leer según la tarea.
5. Solo los archivos que indique el context pack o la fase. **No cargues todo el repositorio.**

## 2. Stack (fijo, no negociable)
- .NET en su **versión LTS vigente** (por defecto .NET 10; `TargetFramework` del perfil, política en `standards/16-framework-versions.md`). ASP.NET Core **Razor Pages**, C# con `Nullable` habilitado.
- EF Core (misma versión mayor que .NET) con **SQL Server o PostgreSQL** (`Database` del perfil), migraciones con `dotnet-ef`.
- Repository + Unit of Work sobre EF Core, Specification pattern. Configuración en `Program.cs` + `Extensions/` (una extensión por área).
- FluentValidation (validación explícita en el handler), OpenTelemetry, Bootstrap 5 y jQuery **locales** (sin CDN), CSP estricta.
- Con seguridad (`Security = enabled`): ASP.NET Core Identity **local con cookie** + 2FA + roles y permisos. Sin proveedores externos.
- Pruebas: xUnit + Testcontainers + AngleSharp (HTML real con antiforgery). Contenedores: Docker. Despliegue opcional: Azure (App Service / Container Apps) o IIS.
- **Llaves:** `Id` y FK siempre `EntityKey` (el tipo de `PrimaryKey` del perfil: Guid, int o long, igual en todas las tablas). Nunca `int`/`long`/`Guid` a mano para un Id.
- **El código se genera con las plantillas del kit**: `dotnet new kitweb` (solución) y `dotnet new kitweb-entity` (cada entidad con sus páginas). No se copia código desde los md.
- **Prohibido**: AutoMapper, MediatR (salvo ADR), lógica o consultas en los `PageModel`, `DbContext` en una página, `DateTime.Now`, SQL concatenado, secretos en `appsettings.json`, scripts inline, `style=""` y CDN.

## 3. Mapa del repositorio

| Carpeta | Qué es | ¿Se edita en un proyecto? |
|---|---|---|
| `standards/` | Reglas: arquitectura, persistencia, páginas, auth, entidades… (enlazan al código real). Índice: `standards/00-INDEX.md` | **No** (solo con `upgrade-kit`) |
| `templates/` | Plantillas `dotnet new`: `web/` (`kitweb`) y `webentity/` (`kitweb-entity`). Fuente de verdad del código | **No** (solo con `upgrade-kit`) |
| `ai/implementation-phases.md` | Fases de construcción: qué leer y verificar en cada una | **No** |
| `ai/roles/` | Roles especializados (analista, arquitecto, backend, QA, seguridad...) | **No** |
| `ai/workflows/` | Flujos paso a paso (`project-init`, `new-entity`, `code-review`...) | **No** |
| `ai/context-packs.md` | Tarea → archivos mínimos a leer | **No** |
| `ai/suggestions-catalog.md` | Capacidades opcionales para sugerir, con referencias oficiales | **No** |
| `ai/references.md` | Documentación oficial por tema y cómo buscar en ella | **No** |
| `docs/sources.md` | Páginas y videos que agrega el usuario, y las reglas para usarlos | **Sí** |
| `docs/` | Lo propio del proyecto: visión, requerimientos, dominio, módulos, decisiones, estado | **Sí**, siempre actualizado |
| `src/`, `tests/`, `{Project}.slnx` | Código de la solución (generado con `kitweb`) | Sí |
| `.claude/`, `.agents/`, `.opencode/`, `opencode.json`, `.cursor/`, `.vscode/`, `.github/copilot-instructions.md`, `.mcp.json` | Adaptadores por herramienta (Claude Code, opencode, Hermes, Cursor, Copilot…) y MCP de Microsoft Learn. Qué lee cada una: `ai/tools-setup.md` | No |

## 4. Cómo trabajar una tarea
1. **Clasifica** la tarea (inicializar proyecto, nuevo módulo, nueva entidad, página, cambio de BD, revisión, incidente...).
2. Abre el **flujo** correspondiente en `ai/workflows/` y síguelo paso a paso. Si ningún flujo encaja, usa `new-feature.md`.
3. Carga el **context pack** de esa tarea (`ai/context-packs.md`).
4. Adopta el **rol** que indique el flujo (`ai/roles/`). Si tu herramienta tiene subagentes, delega en ellos.
5. Implementa respetando los standards. Ante una duda de negocio, **pregunta**; no inventes. Ante una duda técnica (API, versión, rendimiento), **consulta la documentación oficial** (`ai/references.md`; MCP de Microsoft Learn si está conectado) en lugar de responder de memoria. Mira también si `docs/sources.md` tiene una fuente del usuario sobre ese tema.
6. Cumple la **Definition of Done** (sección 7) antes de dar la tarea por terminada.

Flujos disponibles: `project-init`, `new-module`, `new-entity`, `new-feature`, `razor-page`, `database-change`, `test-generation`, `code-review`, `security-review`, `performance-review`, `log-analysis`, `incident-response`, `record-decision`, `docs-sync`, `upgrade-kit`, `upgrade-dotnet`.

## 5. Reglas de oro
Resumen; el detalle está en `standards/01-solution-architecture.md`.
1. `PageModel` → Services → `IUnitOfWork`/`IRepository` → `DbContext`. Nunca saltarse capas: "conexión directa" es sin HTTP, no sin services.
2. Los services devuelven `Result`/`Result<T>`. Los errores se declaran en `{Entity}Errors`. La página los traduce con `KitPageModel` (`PageWithError`, `RedirectWithMessage`).
3. A la vista solo llegan DTOs y formularios (`{Entity}Dto`, `Create/Update{Entity}Request`), nunca entidades EF.
4. Todo POST valida con FluentValidation (`ValidateAsync`) y, si sale bien, redirige (patrón PRG). Nunca devolver la página tras un POST exitoso.
5. Las consultas con filtro, orden o paginación usan una `Specification<T>`. Prohibido paginar sin orden.
6. La auditoría y el soft delete son automáticos (interceptor). No asignarlos a mano.
7. Las escrituras de varios pasos van en `uow.ExecuteInTransactionAsync`, sin efectos externos dentro.
8. `CancellationToken` en todo handler y método async. Fechas UTC con `TimeProvider`; la vista convierte con `DisplayTime`.
9. Con seguridad: cada página lleva `[HasPermission(...)]` **en la clase del PageModel** (Razor Pages ignora los atributos en `OnGet`/`OnPost`). Lectura y escritura van en páginas distintas.
10. **Nunca crear entidades de ejemplo.** Las entidades salen de `docs/05-domain-model.md` y `docs/modules/`, y se generan con `kitweb-entity`.
11. Construir **por fases** (`ai/implementation-phases.md`): una fase o una entidad por sesión, con su verificación en verde.
11b. **Código corto y rápido** (`standards/18-lean-code.md`): solo lo que se pidió, métodos cortos con la forma que ya existe, sin capas ni helpers nuevos, la colección correcta y un solo `ToList`.
12. Si algo contradice un standard, se registra un ADR (`ai/workflows/record-decision.md`) antes de hacerlo.

## 6. Idioma y estilo
- Comunicación con el usuario, documentación y textos de la interfaz en **español**.
- Identificadores de código (clases, métodos, rutas de páginas, tablas) en **inglés**. Comentarios en español, breves y solo cuando aportan.
- Mensajes de error para el usuario final en español, dentro de `{Entity}Errors` y de los validadores (`WithName`).

## 7. Definition of Done (toda tarea con código)
- [ ] `dotnet format` aplicado y `dotnet build` sin errores ni warnings nuevos.
- [ ] Tests nuevos o actualizados (de páginas con AngleSharp o de services), y `dotnet test` en verde.
- [ ] Migración creada si cambió el modelo, con el SQL generado revisado.
- [ ] Permisos registrados y aplicados en la clase de cada página (perfil con seguridad).
- [ ] Sin scripts inline ni `style=""` en las vistas (la CSP los bloquea).
- [ ] `docs/` actualizado: módulo, índice de requerimientos y permisos si aplica (`ai/workflows/docs-sync.md`).
- [ ] `docs/ai/PROJECT_STATUS.md` actualizado.
- [ ] Lecciones o trampas nuevas anotadas en `docs/ai/AI_MEMORY.md`.

## 8. Comandos frecuentes
```bash
dotnet build
dotnet test
dotnet run --project src/{Project}.Web
dotnet new kitweb-entity -n Customer --app {Project} --security true --database postgresql
dotnet ef migrations add <Nombre> -p src/{Project}.Web -o Infrastructure/Persistence/Migrations
dotnet ef database update -p src/{Project}.Web
dotnet user-secrets set "<Clave>" "<Valor>" --project src/{Project}.Web
```

## 9. Verificación
- `python scripts/check-kit.py` comprueba enlaces, que cada flujo y cada rol tengan su adaptador, y el tamaño de los archivos.
- **¿Kit o proyecto?** Un clon recién creado del kit es idéntico al repositorio del kit: decide por lo que pide el usuario. Si pide crear o inicializar una aplicación (o `docs/00-MASTER_CONTEXT.md` tiene `{{...}}` y no pidió cambiar el kit), es un proyecto: `project-init`. Si pide cambiar las plantillas, los standards o el asistente del kit, sigue `MAINTAINING.md`. Después de `project-init` ya no quedan `tools/` ni `MAINTAINING.md`.
- Claude Code aplica además hooks automáticos (`.claude/settings.json`). Con otras IAs, cumplir lo mismo a mano: nada de secretos en `appsettings*.json`, no editar `standards/` ni `ai/` en un proyecto y no terminar sin `dotnet build`.

## 10. Para modelos con contexto limitado (IA local)
- Configuración de cada herramienta (opencode, Hermes…) y del servidor del modelo (contexto de 32K+, tool calling): `ai/tools-setup.md`.
- Lee **solo** el context pack de la tarea o la fase actual. Cada archivo de `ai/` y `standards/` se entiende por sí solo.
- Sigue `ai/implementation-phases.md`: una fase o una entidad por sesión, guardando el avance en `PROJECT_STATUS.md`. Compila entre pasos.
- Genera con las plantillas en lugar de escribir código largo: menos tokens y menos errores.
- Si no tienes acceso web, usa `ai/references.md` y `ai/suggestions-catalog.md` como referencia y marca las versiones de paquetes como "verificar".
