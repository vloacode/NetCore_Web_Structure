# NetCore_Web_Structure

Kit para que una IA (Claude Code, opencode, Hermes Agent, Cursor, Copilot, Codex, con modelos en la nube o locales) construya **aplicaciones web ASP.NET Core con Razor Pages** (versión LTS vigente de .NET, hoy .NET 10) con **SQL Server o PostgreSQL**, siempre con la misma arquitectura, de principio a fin: desde la entrevista inicial hasta el código, las pruebas y la documentación.

Es el kit hermano de [NetCore_API_Structure](https://github.com/vloacode/NetCore_API_Structure): misma filosofía y misma capa de datos, pero **sin API**. Las páginas hablan directo con la base de datos a través de los services del mismo proceso.

> Versión **1.2.0** (novedades en `CHANGELOG.md`). Todas las combinaciones (con o sin seguridad × SQL Server o PostgreSQL × llave Guid, int o long) se verifican generando, migrando y corriendo sus tests contra bases reales.

**Stack:** Razor Pages · services con `Result<T>` · EF Core con Repository + Unit of Work + Specification · FluentValidation · `Program.cs` como índice con `Extensions/` por área · Bootstrap 5 local · CSP estricta · OpenTelemetry · Identity local con cookie + 2FA + permisos (opcional). Sin MediatR ni AutoMapper.

```
PageModel → Service (Result<T>) → IUnitOfWork / IRepository → AppDbContext
```

## Empezar en 1 minuto

**Requisitos:** [.NET 10 SDK](https://dotnet.microsoft.com/download) · [Docker Desktop](https://www.docker.com/products/docker-desktop/) (si la base va en un contenedor y para los tests) · Git (opcional).

```bash
dnx NetCoreWebKit
```

Un asistente paso a paso, como `npm create vue@latest`, pregunta:
- el nombre;
- si el sitio lleva usuarios (login, 2FA, roles y permisos, páginas de administración) o es público;
- la **llave primaria** de todas las tablas y sus relaciones (`Guid` por defecto, `int` o `long`);
- la base de datos (PostgreSQL o SQL Server) y **dónde está**: un contenedor Docker que crea él mismo, instalada en tu máquina, un servidor o "después". Si la base ya tiene tablas, te las muestra y ofrece respaldarlas o reutilizarlas: **nunca borra datos**;
- los emails;
- **dónde guardar los secretos**: user-secrets, variables de entorno o un appsettings local que no se sube a git.

Después genera la solución, copia la guía para IA, prueba la conexión, guarda los secretos, compila, crea la migración y te muestra cómo correrla.

- **Sin preguntas** (IA, CI, scripts): `dnx NetCoreWebKit -- --name MiWeb --security --database postgresql --email smtp --db-location docker --yes` (ver `--help`).
- **Visual Studio**: con las plantillas instaladas, *Archivo → Nuevo proyecto → "ASP.NET Core Razor Pages (kit NetCore_Web_Structure)"* muestra las mismas opciones.

> El asistente se publica en NuGet al crear el primer tag (`MAINTAINING.md`). Mientras tanto, usa las plantillas directamente (abajo) o `dotnet run --project tools/NetCoreWebKit`.

## Qué patrones usa y por qué

Repository, Onion y "por features" no compiten: cada uno responde una pregunta distinta, y el kit los combina en **un solo proyecto**.

| Patrón | Qué pregunta responde | Dónde se ve |
|---|---|---|
| **Repository + Unit of Work** | ¿Cómo accedo a los datos? | `IRepository<T>` e `IUnitOfWork` en `Application/`, implementados en `Infrastructure/Persistence/` |
| **Capas estilo Onion** | ¿Quién puede depender de quién? | `Domain/` ← `Application/` ← `Infrastructure/` ← `Web/`, `Pages/` y `Extensions/` |
| **Por features** | ¿Dónde busco el código de algo? | `Features/Customers/` reúne entidad, contratos y service; sus páginas van en `Pages/Customers/` |

```
Web / Pages ──► Infrastructure ──► Application ──► Domain      (dependencias: siempre hacia adentro)
PageModel → Service (Result<T>) → IUnitOfWork / IRepository → AppDbContext      (una petición)
```

- **¿Por qué un solo proyecto y no cuatro?** Se navega y se compila más fácil, y para una aplicación única mantenida por una persona o un equipo pequeño da lo mismo. Lo que se pierde es que el compilador impida saltarse una capa; por eso lo comprueban los tests: si `Application` usa algo de `Infrastructure`, o un service recibe el `DbContext`, `dotnet test` falla y dice el archivo y la línea (`LayerDependencyTests`, `ArchitectureTests`).
- **Una concesión a propósito:** la configuración de EF Core de cada entidad vive junto a ella en `Features/`, en vez de en `Infrastructure/`. No es Onion puro, pero crear o cambiar una entidad se hace en una sola carpeta.
- **¿Cuándo separar en proyectos?** Con varios equipos, o si el dominio se comparte entre aplicaciones. Las capas ya están separadas: ver "Variante multi-proyecto" en `standards/01-solution-architecture.md`.

## Qué incluye

| Parte | Para qué sirve |
|---|---|
| `AGENTS.md` | Entrada universal para cualquier IA: stack, reglas, mapa y Definition of Done |
| `CLAUDE.md` | Lo mismo para Claude Code, más cómo usar sus comandos y subagentes |
| Adaptadores por herramienta | Claude Code (`.claude/`), opencode (`.opencode/`, `opencode.json`), Hermes Agent y estándar agentskills.io (`.agents/skills/`), Cursor, Copilot. Funcionan igual con modelos en la nube, locales o privados: `ai/tools-setup.md` |
| `tools/NetCoreWebKit/` | El asistente `dnx NetCoreWebKit` (pasos interactivos o flags) |
| `templates/` | Plantillas `dotnet new`: `kitweb` (la solución completa según el perfil) y `kitweb-entity` (cada entidad: lógica en `Features/{Entities}/` + 5 páginas en `Pages/{Entities}/` + test). Son la fuente de verdad del código |
| `standards/` | Las reglas: arquitectura, persistencia, páginas, autenticación, entidades, seguridad (CSP, antiforgery, cookies), interfaz, testing y despliegue. Cortos y enlazados al código real |
| `ai/implementation-phases.md` | Construcción por fases: qué leer, producir y verificar en cada una, para no cargar todo el kit de una vez |
| `ai/workflows/` | Flujos paso a paso: `project-init`, `new-entity`, `razor-page`, `code-review`, `incident-response`… |
| `ai/roles/` | Roles especializados: analista, arquitecto, backend, QA, seguridad, DevOps… |
| `ai/context-packs.md` | Qué archivos leer para cada tarea (ahorra contexto) |
| `ai/suggestions-catalog.md` | Capacidades opcionales que la IA sugiere (htmx, exportación, QR de 2FA, caché, jobs…), con referencias oficiales |
| `ai/references.md` + `.mcp.json` | Documentación oficial para consultar (y MCP de Microsoft Learn para buscarla en vivo) |
| `docs/sources.md` | Tus propias fuentes: pega una página, blog o video y la IA lo revisa cuando el tema coincida |
| `docs/` | Plantillas de la documentación del proyecto, que llena `/project-init` |
| `design/` | Decisiones de diseño del propio kit (no se copian a los proyectos) |

## Qué trae un proyecto generado

- **Páginas delgadas** sobre `KitPageModel`: validación explícita con FluentValidation, patrón PRG con mensajes, errores de negocio en el formulario, 404/403 con el layout del sitio, `/Error` con trace id.
- **CRUD por entidad** con `kitweb-entity`: listado con búsqueda y paginación, detalle, alta, edición con concurrencia optimista y borrado lógico con confirmación.
- **Seguridad por defecto**: CSP estricta sin inline ni CDN, antiforgery, HTTPS/HSTS, rate limiting, llaves de Data Protection persistentes y, con usuarios, Identity con cookie, lockout, 2FA, permisos por página y bitácora de seguridad.
- **Tests de verdad**: páginas reales por HTTP contra el motor real (Testcontainers), con su token antiforgery, más tests de arquitectura que hacen cumplir las reglas.

## Modos de creación
`project-init` empieza siempre preguntando el modo:

1. **Estándar con seguridad**: arquitectura completa + Identity local con cookie + 2FA + usuarios, roles y permisos, con páginas de cuenta y administración.
2. **Estándar sin seguridad**: lo mismo sin usuarios, para sitios públicos. Mantiene HTTPS, CSP, antiforgery, rate limiting y validación.
3. **Entrevista completa**: la IA pregunta por negocio, seguridad, datos, integraciones y despliegue, y ajusta todo a las respuestas.

En los tres modos la IA sugiere de forma proactiva capacidades adicionales con referencias actuales.

## Otras formas de crear un proyecto
1. En GitHub, pulsa **Use this template** → **Create a new repository** (o copia el contenido de este repositorio).
2. Abre el repositorio nuevo con tu IA.
3. Pídele que inicialice el proyecto:
   - Claude Code, GitHub Copilot (agent mode o CLI), Grok Build, opencode y Hermes Agent: `/project-init`
   - Codex: `$project-init` (o elegirla en `/skills`)
   - Cualquier otra IA: "Lee AGENTS.md y ejecuta ai/workflows/project-init.md".

   Con modelos locales (opencode, Hermes con Ollama, LM Studio, llama.cpp…) usa un contexto de 32K o más con tool calling; la configuración de cada herramienta está en `ai/tools-setup.md`. Si descargaste el ZIP en vez de clonar, ejecuta `git init` primero: las herramientas buscan las skills desde la raíz de git.
4. Responde la elección de modo y la entrevista, revisa los documentos que genera y aprueba la creación del código.
5. La IA genera la solución con el asistente del kit, quita los archivos que solo sirven para mantener el kit y luego avanza **por fases** (una entidad o una capacidad por sesión), dejando el estado en `docs/ai/PROJECT_STATUS.md`.

Sin IA también se puede usar directamente. Lo más simple es el asistente desde el clon (hace todos los pasos de abajo):
```bash
dotnet run --project tools/NetCoreWebKit
```
O a mano, con las plantillas:
```bash
dotnet new install ./templates/web
dotnet new install ./templates/webentity
dotnet new kitweb -n MiWeb --security true --database postgresql
cd MiWeb
dotnet new kitweb-entity -n Customer --app MiWeb --security true --database postgresql
```
Luego:
1. **Registrar la entidad**: copiar las líneas del comentario `REGISTRO` al inicio de `src/MiWeb.Web/Features/Customers/Customer.cs` (DbSet, permisos y enlace del menú) y borrar el comentario. Hasta hacerlo, el proyecto no compila.
2. **Migración** (la primera crea también las tablas de usuarios): `dotnet ef migrations add InitialCreate -p src/MiWeb.Web -o Infrastructure/Persistence/Migrations`.
3. **Correr con Docker** (base, emails de prueba y sitio): `cp .env.example .env`, poner claves propias en `.env` y `docker compose up --build` → `http://localhost:8080`. El admin es `Seed:AdminEmail` de `appsettings.json` con la contraseña `ADMIN_PASSWORD` del `.env`.
   - **Sin Docker para el sitio**: guardar la conexión y la contraseña del admin con `dotnet user-secrets set "ConnectionStrings:Default" "<cadena>" -p src/MiWeb.Web` y `dotnet user-secrets set "Seed:AdminPassword" "<clave>" -p src/MiWeb.Web`, luego `dotnet ef database update -p src/MiWeb.Web` y `dotnet run --project src/MiWeb.Web` → `https://localhost:7200`.
4. **Tests**: `dotnet test` (necesita Docker: levanta la base real con Testcontainers).

## Cómo seguir trabajando
- Nueva entidad: `/new-entity` (o "sigue ai/workflows/new-entity.md"), que usa `dotnet new kitweb-entity`.
- Página nueva o cambio de una página: `/razor-page`.
- Nuevo módulo, cambio de BD, revisiones, incidentes: ver la lista de flujos en `AGENTS.md`.

## Actualizar un proyecto existente al kit nuevo
Compara `KIT_VERSION` del proyecto con el de este repositorio y ejecuta `/upgrade-kit`. Solo se actualizan `standards/`, `templates/`, `ai/` y los adaptadores; `docs/` y `src/` del proyecto no se tocan.

## Contribuir
Cómo se mantiene, verifica y publica el kit: `MAINTAINING.md`. La evaluación y las decisiones de diseño: [`design/ADR-0001-kit-razor-pages.md`](design/ADR-0001-kit-razor-pages.md).

## Licencia
[GNU AGPL-3.0](LICENSE). Puedes usar, modificar y redistribuir este kit, pero **cualquier obra derivada, incluidas las aplicaciones web generadas con él, debe publicar su código fuente bajo la misma licencia**, también cuando solo se ofrece como servicio por la red. Las librerías de terceros en `templates/web/src/KitWeb.Web/wwwroot/lib` (Bootstrap, jQuery, jQuery Validation) conservan su licencia MIT, incluida junto a cada una.
