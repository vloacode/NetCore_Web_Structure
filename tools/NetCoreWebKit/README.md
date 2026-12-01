# NetCoreWebKit

**Asistente paso a paso para crear aplicaciones web ASP.NET Core Razor Pages (.NET 10) listas para producción**, con una arquitectura fija y una guía para que cualquier IA (Claude Code, opencode, Hermes Agent, Cursor, Copilot, Codex — en la nube o con modelos locales) siga construyendo el proyecto de la misma forma.

*Step-by-step wizard (like `npm create vue@latest`) that scaffolds a production-ready ASP.NET Core Razor Pages app: services with Result<T>, EF Core with Repository + Unit of Work, optional local Identity with cookies + 2FA + permissions, strict CSP, SQL Server or PostgreSQL, page tests with Testcontainers + AngleSharp, CI, Docker, and an AI guide for coding agents. Docs in Spanish. License: AGPL-3.0.*

```bash
dnx NetCoreWebKit
```

Requisitos: **.NET 10 SDK**. Docker solo si la base de datos va en un contenedor.

---

## Qué pregunta

1. **Nombre** del proyecto (PascalCase, ej. `MiWeb`).
2. **Tipo de sitio**: con usuarios (login con cookie, 2FA, roles y permisos, páginas de cuenta y de administración) o público.
3. **Base de datos**: PostgreSQL o SQL Server.
4. **Llave primaria** de todas las tablas (usuarios, roles y entidades): `Guid` v7 (por defecto), `int` o `long`. Las relaciones usan el mismo tipo.
5. **Emails** (con usuarios): SMTP real con MailKit (más Mailpit para probar en local) o solo al log.
6. **Dónde está la base**:
   - **Docker**: crea el contenedor, con clave aleatoria y un puerto libre;
   - **instalada en tu máquina** (PostgreSQL, SQL Server, LocalDB o Express, con autenticación de Windows si quieres);
   - **un servidor** (host, usuario, contraseña oculta, SSL / TrustServerCertificate);
   - **después**.

   Antes de guardar nada, **prueba la conexión** y dice qué falló si no conecta.

   Si la base **ya tiene tablas** (por ejemplo, Identity creado por otra app), te muestra cuáles hay y cuántas filas tienen, y pregunta qué hacer. **Nada se borra**:
   - **Respaldar y crear nuevas** (recomendado si hay datos): las tablas que chocan se mueven intactas, con datos, índices y relaciones, a un esquema `kit_backup_<fecha>` de la misma base, y se crean las nuevas.
   - **Usar las existentes y crear lo que falte**: crea solo las tablas y columnas que faltan, copia antes en `kit_backup_<fecha>` las tablas que modifica y registra la migración como aplicada.
   - Si Identity ya existe con **otro tipo de llave** (Guid, int o long), te lo dice y propone usar ese mismo tipo; reutilizar tablas con llaves de otro tipo no se permite porque rompería las relaciones.
   - **Usar otra base** (otro nombre) o **no tocarla**.

   Antes de aplicar te muestra el plan, con la opción de ver el SQL exacto, y todo va en una transacción.
7. **Dónde guardar los secretos**: user-secrets, variables de entorno y/o `appsettings.Development.local.json` (ignorado por git). Puedes marcar uno, varios o todos.
8. **Git**: inicializar el repositorio o no.

Luego genera la solución, copia la guía para IA, levanta la base, guarda los secretos, compila, crea la migración inicial y te muestra cómo correrla, incluida la contraseña del admin, que se ve **una sola vez**.

## Sin preguntas (IA, CI, scripts)

Cada pregunta tiene su opción:

```bash
# Sitio con usuarios + PostgreSQL en Docker + emails SMTP
dnx NetCoreWebKit -- --name MiWeb --security --database postgresql --email smtp --db-location docker --yes

# Sitio público + SQL Server en un servidor existente; la conexión viaja por variable de entorno
KIT_DB_CONNECTION="Server=sql01;Database=MiWebDb;User Id=app;Password=...;TrustServerCertificate=True" \
  dnx NetCoreWebKit -- --name MiWeb --public --database sqlserver --db-location server --yes

# Secretos en todos los destinos
dnx NetCoreWebKit -- --name MiWeb --security --database postgresql --db-location docker --secrets user-secrets,env,appsettings --yes
```

| Opción | Valores | Por defecto |
|---|---|---|
| `-n`, `--name` | Nombre en PascalCase | (se pregunta) |
| `--security` / `--public` | Sitio con usuarios o público | con usuarios |
| `--database` | `postgresql` · `sqlserver` | `postgresql` |
| `--key` | `guid` · `int` · `long`: llave primaria de todas las tablas y sus FK | `guid` |
| `--email` | `smtp` · `log` (solo con usuarios) | `smtp` |
| `--db-location` | `docker` · `local` · `server` · `later` | `docker` |
| `--connection` | Cadena de conexión (mejor: variable `KIT_DB_CONNECTION`) | — |
| `--apply-migrations` / `--no-apply-migrations` | Crear las tablas | sí en docker/local, **no** en server |
| `--existing-db` | Si la base ya tiene tablas: `backup` · `reuse` · `skip` | se pregunta (sin preguntas: obligatorio) |
| `--secrets` | `user-secrets`, `env`, `appsettings` (separados por coma) | `user-secrets` |
| `--persist-env` | Con `env` en Windows: guardar también como variables de usuario | no |
| `--git` / `--no-git` | Inicializar git | sí |
| `-o`, `--output` | Carpeta destino | `./<nombre>` |
| `-y`, `--yes` | No preguntar nada | — |

`dnx NetCoreWebKit -- --help` muestra la ayuda completa.

## Qué genera

```
MiWeb/
├── MiWeb.slnx · Directory.Build.props · Directory.Packages.props · Dockerfile · docker-compose.yml
├── src/MiWeb.Web/
│   ├── Program.cs              ← índice del arranque: servicios por área + pipeline HTTP
│   ├── Extensions/             ← Persistence, Security, Application, WebUi, Observability
│   ├── Features/{Entidades}/   ← lógica de cada entidad: entidad, contratos, service (dotnet new kitweb-entity)
│   ├── Pages/                  ← {Entidades}/ (Index, Details, Create, Edit, Delete), Account/, Admin/, Shared/
│   ├── Domain/ · Application/ · Infrastructure/ · Web/
│   └── wwwroot/                ← Bootstrap 5 y jQuery locales (sin CDN), site.css, site.js
├── tests/MiWeb.IntegrationTests/   ← xUnit v3 + Testcontainers (base real) + AngleSharp + tests de arquitectura
├── .github/workflows/ci.yml + dependabot.yml
└── AGENTS.md · ai/ · standards/ · docs/ · adaptadores para cada IA
```

- **Arquitectura**: PageModel → services con `Result<T>` → Repository + Unit of Work + Specification sobre EF Core. Sin API ni HTTP interno: "conexión directa" a través de los services. FluentValidation explícita, patrón PRG, `KitPageModel`. Sin MediatR ni AutoMapper.
- **Seguridad** (opcional): ASP.NET Core Identity local con cookie (`Secure`, `HttpOnly`, revalidación cada 5 min), 2FA TOTP con códigos de recuperación, permisos por rol en la clase de cada página, páginas de cuenta y de administración en español, bitácora de seguridad.
- **Base segura en todos los perfiles**: CSP estricta sin inline ni CDN, antiforgery, llaves de Data Protection en la BD, rate limiting, headers, páginas de error con trace id.
- **Robustez**: auditoría y soft delete automáticos, concurrencia optimista con `RowVersion` en los formularios, timeouts, health checks, OpenTelemetry, Forwarded Headers para proxies.
- **Calidad**: analizadores con warnings como errores en Release, `dotnet format`, tests de páginas reales con la base real, CI con chequeo de paquetes vulnerables.

## Después de crear el proyecto

```bash
cd MiWeb
dotnet run --project src/MiWeb.Web                     # https://localhost:7200
dotnet new kitweb-entity -n Customer --app MiWeb --security true --database postgresql
dotnet test                                            # requiere Docker (Testcontainers)
```

**Con IA**: abre la carpeta y escribe `/project-init` (Claude Code u opencode) o pide "lee AGENTS.md y ejecuta ai/workflows/project-init.md". La IA sigue con la entrevista del negocio, la documentación y las entidades, **fase por fase**.

| Herramienta | Qué usa del proyecto |
|---|---|
| Claude Code | `CLAUDE.md`, `.claude/skills/`, `.claude/agents/`, `.mcp.json` |
| opencode | `AGENTS.md`, `.opencode/commands/`, `.opencode/agents/`, `opencode.json` |
| Hermes Agent | `AGENTS.md`, `.agents/skills/` (correr `hermes skills trust` una vez) |
| Cursor · Copilot · Codex | `.cursor/rules/`, `.github/copilot-instructions.md`, `AGENTS.md`, `.agents/skills/` |

**Modelos locales** (Ollama, llama.cpp, LM Studio, vLLM): sírvelos con **32K de contexto o más** y **tool calling** activo. Si no, la IA no ve las instrucciones ni las skills. Detalle en `ai/tools-setup.md` dentro del proyecto.

## Más información

- Repositorio, plantillas y documentación: https://github.com/vloacode/NetCore_Web_Structure
- Novedades de cada versión: `CHANGELOG.md` del repositorio
- Kit hermano para APIs: https://github.com/vloacode/NetCore_API_Structure
- Licencia: **AGPL-3.0**. Los proyectos generados contienen código del kit: si los distribuyes o los ofreces como servicio por la red, debes publicar su código fuente bajo la misma licencia.
