# NetCore_Web_Structure

Kit para que una IA (Claude Code, opencode, Hermes Agent, Cursor, Copilot, Codex, con modelos en la nube o locales) construya **aplicaciones web ASP.NET Core con Razor Pages** (versión LTS vigente de .NET, hoy .NET 10) con **SQL Server o PostgreSQL**, siempre con la misma arquitectura, de principio a fin.

Es el kit hermano de [NetCore_API_Structure](https://github.com/vloacode/NetCore_API_Structure): misma filosofía y misma capa de datos, pero **sin API**. Las páginas hablan directo con la base de datos a través de los services del mismo proceso.

> **Estado:** en construcción. La evaluación y el plan están en [`docs/decisions/ADR-0001-kit-razor-pages.md`](docs/decisions/ADR-0001-kit-razor-pages.md).

## Stack previsto
Razor Pages · services con `Result<T>` · EF Core con Repository + Unit of Work + Specification · FluentValidation · `Program.cs` como índice con `Extensions/` por área · OpenTelemetry · Identity local con cookie (opcional) · Bootstrap 5. Sin MediatR ni AutoMapper.

```
PageModel → Service (Result<T>) → IUnitOfWork / IRepository → AppDbContext
```

## Cómo se va a usar (cuando esté listo)
```bash
dnx NetCoreWebKit                                  # asistente interactivo
dotnet new kitweb -n MiWeb --security true --database postgresql
dotnet new kitweb-entity -n Customer --app MiWeb --security true --database postgresql
```

## Licencia
[GNU AGPL-3.0](LICENSE). Puedes usar, modificar y redistribuir este kit, pero **cualquier obra derivada, incluidas las aplicaciones web generadas con él, debe publicar su código fuente bajo la misma licencia**, también cuando solo se ofrece como servicio por la red.
