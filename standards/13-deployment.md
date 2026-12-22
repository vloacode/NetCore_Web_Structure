# Despliegue y producción

> **Aplica a:** Todos los perfiles (ítems `[SEC]` solo con seguridad)  
> **Propósito:** Entornos, configuración, Docker, CI con GitHub Actions, migraciones, Azure / IIS y checklist de producción.  
> Índice general: `standards/00-INDEX.md`

## Entornos y configuración
- `ASPNETCORE_ENVIRONMENT`: `Development`, `Testing` (tests de integración), `Staging`, `Production`.
- Orden de configuración de ASP.NET Core (el último gana): `appsettings.json` → `appsettings.{Env}.json` → user-secrets (solo Development) → variables de entorno → argumentos.
- `appsettings.{Env}.json` **sin secretos**. Los secretos llegan por variables de entorno o Key Vault.
- Variables de entorno con `__` para niveles: `ConnectionStrings__Default`, `Jwt__SigningKey`, `Cors__AllowedOrigins__0`.

## Docker
`Dockerfile` en la raíz del repositorio:
→ Código: [`templates/web/Dockerfile`](../templates/web/Dockerfile)
- Las imágenes oficiales de .NET escuchan en el puerto **8080** y traen un usuario sin privilegios (`$APP_UID`).
- Alternativa sin Dockerfile: `dotnet publish -c Release /t:PublishContainer` (soporte de contenedores del SDK).
- `.dockerignore` con `bin/`, `obj/`, `.git/`, `.vs/`, `tests/`, `**/appsettings.*.local.json`.
- `HEALTHCHECK` contra `/health/live` sin `curl` (bash + `/dev/tcp`, disponible en la imagen `aspnet` Debian). Si se cambia a una imagen *chiseled* o Alpine sin bash, mover el chequeo al orquestador.

`docker-compose.yml` para desarrollo local (sitio + base de datos del perfil). Variante SQL Server:
→ Código: [`templates/web/docker-compose.yml`](../templates/web/docker-compose.yml)
Variante PostgreSQL (reemplaza el servicio `db` y la cadena de conexión):
```yaml
  db:
    image: postgres:17
    environment:
      POSTGRES_DB: "{project}_db"
      POSTGRES_USER: "{project}_app"
      POSTGRES_PASSWORD: "${PG_PASSWORD}"
    ports: ["5432:5432"]
    volumes: ["pgdata:/var/lib/postgresql/data"]
  # web → ConnectionStrings__Default: "Host=db;Port=5432;Database={project}_db;Username={project}_app;Password=${PG_PASSWORD}"
```
Usar la versión mayor de PostgreSQL acordada en el proyecto (la imagen oficial publica una etiqueta por versión).

Las variables (`SA_PASSWORD` o `PG_PASSWORD`, `ADMIN_PASSWORD`, `DB_PORT`) van en un archivo `.env` **que no se sube al repositorio** (ya está en `.gitignore`); `.env.example` trae la lista y sí se sube.

## Migraciones en producción
- **Nunca** `Database:ApplyMigrationsOnStartup = true` en producción: con varias instancias compiten, y la app necesitaría permisos de DDL.
- Opción recomendada, **migrations bundle** (ejecutable autocontenido):
```bash
dotnet ef migrations bundle -p src/{Project}.Web -o efbundle --self-contained -r linux-x64
./efbundle --connection "$ConnectionStrings__Default"
```
- Alternativa, script idempotente revisado por un DBA:
```bash
dotnet ef migrations script --idempotent -p src/{Project}.Web -o artifacts/migrate.sql
```
- La migración corre **antes** de desplegar la nueva versión. Cambios destructivos (borrar o renombrar columnas) en dos despliegues: primero compatible hacia atrás, después la limpieza.

## CI y dependencias
Vienen en la plantilla:
- [`.github/workflows/ci.yml`](../templates/web/.github/workflows/ci.yml): restore → `dotnet format --verify-no-changes` → build Release (analizadores) → tests (Testcontainers usa el Docker del runner) → falla si hay paquetes NuGet vulnerables.
- [`.github/dependabot.yml`](../templates/web/.github/dependabot.yml): actualizaciones semanales de NuGet y de las acciones, agrupadas; los saltos de versión mayor de Microsoft/EF Core se hacen con `upgrade-dotnet`, no automáticos.

El despliegue (CD) va en otro workflow o job, que solo corre con la CI en verde: publicar → migrations bundle → desplegar.

## Destinos de despliegue

### Azure App Service (Linux)
- Runtime .NET 10 o contenedor. Configuración en **App Settings** (equivalen a variables de entorno) y secretos con referencias a Key Vault.
- Health check del App Service apuntando a `/health/ready`.
- Despliegue desde GitHub Actions con `azure/webapps-deploy`, autenticando con OIDC (`azure/login`), sin secretos de publicación.

### Base de datos gestionada
- SQL Server → **Azure SQL Database** (o SQL Managed Instance). PostgreSQL → **Azure Database for PostgreSQL – Flexible Server**.
- Conexión con identidad administrada (Microsoft Entra ID) cuando sea posible, en lugar de usuario y contraseña.
- Backups automáticos del servicio + prueba de restauración periódica. On-premise: `BACKUP DATABASE` (SQL Server) o `pg_dump`/`pg_basebackup` (PostgreSQL).

### Azure Container Apps
- Imagen del Dockerfile en Azure Container Registry. Probes: liveness `/health/live`, readiness `/health/ready`.
- Secretos de Container Apps o Key Vault; escalado por peticiones HTTP.

### IIS (Windows Server, on-premise)
- Instalar el **ASP.NET Core Hosting Bundle** de .NET 10.
- `dotnet publish -c Release -o <carpeta>`; el `web.config` lo genera el publish (modelo in-process, `AspNetCoreModuleV2`).
- Application Pool con **"No Managed Code"**.
- Variables de entorno y secretos en la configuración del sitio o del sistema, nunca en archivos del repositorio.

## Checklist de producción
- [ ] `AllowedHosts` con los dominios reales y, con seguridad, `DataProtection:Certificate*` y un `IEmailSender` real: si falta algo, la aplicación no arranca (`standards/09`, "Arranque seguro").
- [ ] `[SEC]` Cada administrador activó 2FA (`Security:RequireAdminTwoFactor`): sin ella no puede usar sus permisos.
- [ ] `ASPNETCORE_ENVIRONMENT=Production`: `/Error` sin detalles en lugar de la página de excepciones de desarrollo.
- [ ] Cadena de conexión con un usuario de BD de **mínimos privilegios** (sin DDL; las migraciones usan otro usuario).
- [ ] HTTPS y HSTS activos (las cookies son `Secure`: sin HTTPS no hay sesión ni formularios). `App:BaseUrl` con la URL pública real `[SEC]`.
- [ ] Rate limiting ajustado a `docs/04-non-functional-requirements.md`; `ReverseProxy:Enabled` + `KnownProxies`/`KnownNetworks` si hay proxy o balanceador (`standards/13a`).
- [ ] Health checks conectados al orquestador o balanceador.
- [ ] Observabilidad: OpenTelemetry o Application Insights con alertas (`standards/10`).
- [ ] Backups de la base de datos y prueba de restauración documentada en `docs/runbooks/`.
- [ ] **Llaves de Data Protection persistentes** (ya en la BD con `PersistKeysToDbContext`): cifran la cookie de sesión, el antiforgery y los enlaces de email. Si se pierden al reiniciar o cada instancia tiene las suyas, todos pierden la sesión y los formularios fallan. Cifradas con el certificado de `DataProtection:*` (`standards/09`).
- [ ] `[SEC]` `IEmailSender` real (SMTP con MailKit, SendGrid, etc.) y plantillas HTML.
- [ ] `[SEC]` Límite de los formularios de cuenta (`RateLimiting:AccountPermitLimit`) ajustado.
- [ ] Logs sin datos sensibles (nunca contraseñas, tokens ni códigos 2FA).
- [ ] Sin CDN ni recursos externos no declarados en la CSP; librerías de `wwwroot/lib` actualizadas.
