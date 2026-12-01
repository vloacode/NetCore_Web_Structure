# Catálogo de sugerencias para aplicaciones web .NET (Razor Pages)

Úsalo en el paso de **sugerencias proactivas** de `project-init` y cada vez que una conversación toque estos temas.

**Cómo usarlo:**
1. Revisa lo que dijo el usuario contra los **disparadores** de cada capacidad.
2. Propón solo las que encajan, explicando en una línea el porqué para *este* proyecto.
3. Si tienes acceso web, confirma la referencia y la **versión vigente del paquete** (nuget.org, Microsoft Learn) y da el enlace. Si no, usa el enlace de aquí y marca "verificar versión".
4. Registra cada sugerencia aceptada o descartada en el ADR inicial (`docs/decisions/`).

Formato: **Disparadores** · **Qué agrega** · **Paquetes** · **Referencia**. El id entre comillas invertidas es el que se anota en `Capabilities` del Perfil del proyecto (`docs/00-MASTER_CONTEXT.md`).

> `health-checks` ya viene incluido en todos los perfiles (`standards/01`); se lista para recordar agregar checks de dependencias.

---

## Acceso y seguridad

### Azure Key Vault para secretos · `key-vault`
- **Disparadores:** despliegue en Azure; varios entornos; auditoría de secretos.
- **Qué agrega:** los secretos (cadenas de conexión, SMTP, password del admin) se leen de Key Vault como configuración; opcionalmente, las llaves de Data Protection se cifran con una clave de Key Vault.
- **Paquetes:** `Azure.Extensions.AspNetCore.Configuration.Secrets`, `Azure.Identity`.
- **Referencia:** https://learn.microsoft.com/aspnet/core/security/key-vault-configuration

### Cifrado en reposo de las llaves de Data Protection · `data-protection-keys`
- **Disparadores:** datos sensibles; auditoría de seguridad; varios entornos con la misma BD.
- **Qué agrega:** las llaves ya se guardan en la BD en todos los perfiles (`standards/09`); esto las cifra con un certificado (`ProtectKeysWithCertificate`) o con Key Vault (`ProtectKeysWithAzureKeyVault`).
- **Paquetes:** ninguno (certificado) o `Azure.Extensions.AspNetCore.DataProtection.Keys`.
- **Referencia:** https://learn.microsoft.com/aspnet/core/security/data-protection/introduction

## Interfaz

### Interactividad sin recargar (htmx) · `htmx`
- **Disparadores:** filtros en vivo; tablas que se actualizan; modales con formularios; "que no recargue toda la página".
- **Qué agrega:** `htmx.min.js` en `wwwroot/lib` (sin CDN, compatible con la CSP) y handlers de página que devuelven partials (`Partial("_Fila", dto)`). El token antiforgery viaja en un header configurado en `site.js`.
- **Paquetes:** ninguno en .NET; htmx (BSD-2).
- **Referencia:** https://htmx.org/docs/ · https://learn.microsoft.com/aspnet/core/razor-pages/

### QR para la verificación en dos pasos · `qr-2fa`
- **Disparadores:** perfil con seguridad y usuarios poco técnicos ("que escaneen el código").
- **Qué agrega:** QR en `Manage/EnableAuthenticator` generado en el servidor (SVG) o con una librería JS **local**; la clave manual sigue visible.
- **Paquetes:** `QRCoder` (MIT) o qrcode.js en `wwwroot/lib`.
- **Referencia:** https://learn.microsoft.com/aspnet/core/security/authentication/identity-enable-qrcodes

### Gráficos y tableros · `charts`
- **Disparadores:** "un dashboard", indicadores, reportes visuales.
- **Qué agrega:** Chart.js en `wwwroot/lib`; los datos llegan como JSON desde un handler (`OnGetDataAsync`) o en un atributo `data-*`, nunca en un `<script>` inline.
- **Paquetes:** ninguno en .NET; Chart.js (MIT).
- **Referencia:** https://www.chartjs.org/docs/

### API para otros sistemas · `companion-api`
- **Disparadores:** una app móvil, otro sistema o un SPA necesitan los mismos datos.
- **Qué agrega:** un proyecto de API (kit NetCore_API_Structure) que **reutiliza los mismos services**: variante multi-proyecto (`standards/01`), JWT para la API y cookie para el sitio. Con ADR.
- **Paquetes:** los del kit de API.
- **Referencia:** https://github.com/vloacode/NetCore_API_Structure

### Idempotencia en operaciones críticas · `idempotency`
- **Disparadores:** pagos; creación de pedidos; "el usuario hizo doble clic".
- **Qué agrega:** PRG ya evita reenviar al recargar; además, un token de un solo uso en el formulario (campo oculto + tabla) para que dos POST iguales no dupliquen, y el botón se deshabilita al enviar (`site.js`).
- **Paquetes:** ninguno.
- **Referencia:** https://learn.microsoft.com/aspnet/core/razor-pages/

### Webhooks (salientes y entrantes) · `webhooks`
- **Disparadores:** "avisar a otros sistemas"; integración con pasarelas de pago, CRM o ERP.
- **Qué agrega:** suscripciones, firma HMAC, reintentos con backoff y registro de entregas. Para webhooks entrantes, verificación de firma.
- **Paquetes:** ninguno; para reintentos, `Microsoft.Extensions.Http.Resilience`.
- **Referencia:** https://www.standardwebhooks.com/

### Exportación CSV / Excel · `export`
- **Disparadores:** "descargar reportes"; "exportar a Excel"; usuarios administrativos.
- **Qué agrega:** handlers `OnGetExportAsync` que devuelven el archivo (`File(...)`) con el mismo filtro del listado, respetando el permiso de lectura.
- **Paquetes:** `CsvHelper`, `ClosedXML`.
- **Referencia:** https://joshclose.github.io/CsvHelper/ · https://github.com/ClosedXML/ClosedXML

## Datos

### Auditoría detallada (historial de cambios) · `temporal-audit`
- **Disparadores:** datos regulados (salud, finanzas); "quién cambió qué y cuándo"; requisitos legales.
- **Qué agrega:** historial completo por fila. SQL Server: **tablas temporales**, soportadas de forma nativa por EF Core. PostgreSQL: no tiene tablas temporales nativas; usar una tabla de auditoría alimentada por un interceptor de EF Core (o triggers, con ADR).
- **Paquetes:** ninguno en SQL Server (EF Core lo soporta); en PostgreSQL, el interceptor de auditoría propio.
- **Referencia:** https://learn.microsoft.com/ef/core/providers/sql-server/temporal-tables

### Multi-tenant · `multi-tenant`
- **Disparadores:** SaaS; "varias empresas usan el sistema"; datos aislados por cliente.
- **Qué agrega:** `TenantId` en las entidades, filtro global por tenant y resolución del tenant por token o subdominio.
- **Paquetes:** ninguno (EF Core query filters).
- **Referencia:** https://learn.microsoft.com/ef/core/miscellaneous/multitenancy

### Búsqueda de texto · `full-text-search`
- **Disparadores:** "buscar por nombre o descripción" en tablas grandes; búsqueda tolerante.
- **Qué agrega:** SQL Server: índices full-text con `EF.Functions.Contains` / `FreeText`. PostgreSQL: `tsvector` + índice GIN (Npgsql lo soporta con `EF.Functions.ToTsVector`), o `pg_trgm` para búsquedas `ILIKE`.
- **Paquetes:** ninguno.
- **Referencia:** https://learn.microsoft.com/sql/relational-databases/search/full-text-search · https://www.npgsql.org/efcore/mapping/full-text-search.html

### Almacenamiento de archivos · `file-storage`
- **Disparadores:** subir documentos, imágenes o adjuntos.
- **Qué agrega:** interfaz `IFileStorage` (disco local en desarrollo, Azure Blob en producción), límites de tamaño, validación de tipo y URLs firmadas.
- **Paquetes:** `Azure.Storage.Blobs`.
- **Referencia:** https://learn.microsoft.com/azure/storage/blobs/storage-quickstart-blobs-dotnet

## Analítica

### Analítica web · `web-analytics`
- **Disparadores:** "saber qué páginas se usan", embudos, campañas.
- **Qué agrega:** Plausible o Matomo (autohospedados, sin cookies de terceros) con su script **local** o su origen agregado a la CSP (`script-src`, `connect-src`), con ADR. Eventos de negocio importantes, además, en la bitácora o una tabla propia desde los services.
- **Paquetes:** ninguno en .NET.
- **Referencia:** https://plausible.io/docs · https://matomo.org/guide/

## Rendimiento

### Caché (HybridCache / output caching) · `caching`
- **Disparadores:** catálogos que cambian poco; lecturas muy frecuentes; páginas públicas con mucho tráfico.
- **Qué agrega:** `HybridCache` (memoria + distribuida, protección contra estampida) en services; output caching solo para páginas públicas sin formularios.
- **Paquetes:** `Microsoft.Extensions.Caching.Hybrid`; para Redis, `Microsoft.Extensions.Caching.StackExchangeRedis`.
- **Referencia:** https://learn.microsoft.com/aspnet/core/performance/caching/hybrid · https://learn.microsoft.com/aspnet/core/performance/caching/output

### Compresión de respuestas · `response-compression`
- **Disparadores:** páginas HTML grandes (tablas extensas); usuarios con conexión lenta. Solo si no lo hace ya el proxy o el servidor (los archivos estáticos ya salen comprimidos con `MapStaticAssets`).
- **Qué agrega:** Brotli/Gzip.
- **Paquetes:** ninguno.
- **Referencia:** https://learn.microsoft.com/aspnet/core/performance/response-compression

## Procesos y mensajería

### Jobs en segundo plano · `background-jobs`
- **Disparadores:** tareas programadas (limpiezas, recordatorios, cierres diarios); procesos largos; importaciones.
- **Qué agrega:** `BackgroundService` para lo simple; Hangfire si se necesitan reintentos, panel y cron.
- **Paquetes:** ninguno o `Hangfire.AspNetCore` + `Hangfire.SqlServer`.
- **Referencia:** https://learn.microsoft.com/aspnet/core/fundamentals/host/hosted-services · https://www.hangfire.io/

### Outbox / eventos de dominio · `outbox`
- **Disparadores:** "cuando pase X, hacer Y" con garantía; webhooks o emails que no deben perderse; integración entre servicios.
- **Qué agrega:** tabla outbox escrita en la misma transacción y un procesador en segundo plano que publica.
- **Paquetes:** ninguno (patrón) o un bus de mensajes si ya existe.
- **Referencia:** https://microservices.io/patterns/data/transactional-outbox.html

### Email real (SMTP) · `email-smtp` — en la plantilla: `--email smtp`
- **Disparadores:** perfil con seguridad (confirmaciones, reset); notificaciones a usuarios.
- **Qué agrega:** `IEmailSender` con SMTP y plantillas HTML. Reemplaza al `LoggingEmailSender`.
- **Paquetes:** `MailKit`.
- **Referencia:** https://github.com/jstedfast/MailKit

### Tiempo real · `realtime-signalr`
- **Disparadores:** notificaciones en vivo; tableros que se actualizan; chat; estado de procesos.
- **Qué agrega:** hub de SignalR autenticado con la misma cookie de sesión; el cliente JS en `wwwroot/lib` y `connect-src 'self'` ya lo permite.
- **Paquetes:** ninguno (incluido en ASP.NET Core).
- **Referencia:** https://learn.microsoft.com/aspnet/core/signalr/introduction

### Llamadas HTTP resilientes a terceros · `http-resilience`
- **Disparadores:** integración con APIs externas (pagos, gobierno, proveedores).
- **Qué agrega:** `HttpClient` tipado con reintentos, timeout y circuit breaker.
- **Paquetes:** `Microsoft.Extensions.Http.Resilience`.
- **Referencia:** https://learn.microsoft.com/dotnet/core/resilience/http-resilience

## Borde / reverse proxy

### Nginx · `nginx`
- **Disparadores:** despliegue en un servidor Linux o VM propia; varios sitios en el mismo servidor; HTTPS con Let's Encrypt; protección en el borde.
- **Qué agrega:** TLS, enrutamiento por dominio, límites y compresión delante de Kestrel. El sitio activa `ReverseProxy:Enabled`. No aplica en Azure App Service/Container Apps ni en IIS.
- **Paquetes:** ninguno en el sitio (imagen `nginx:stable-alpine`).
- **Implementa:** `standards/13a-reverse-proxy-nginx.md`.
- **Referencia:** https://learn.microsoft.com/aspnet/core/host-and-deploy/linux-nginx

### YARP · `yarp`
- **Disparadores:** se quiere un proxy/API gateway escrito en .NET (enrutamiento, transformaciones, autenticación centralizada) o un equipo que solo maneja .NET.
- **Qué agrega:** un proyecto ASP.NET Core que hace de reverse proxy configurable por código o `appsettings`.
- **Paquetes:** `Yarp.ReverseProxy`.
- **Referencia:** https://learn.microsoft.com/aspnet/core/fundamentals/servers/yarp/yarp-overview

### Caddy · `caddy`
- **Disparadores:** se quiere HTTPS automático (emisión y renovación de certificados) con mínima configuración en un servidor propio.
- **Qué agrega:** reverse proxy con TLS automático. Misma configuración de `ReverseProxy` en el sitio que con Nginx.
- **Paquetes:** ninguno (imagen `caddy`).
- **Referencia:** https://caddyserver.com/docs/

## Operación

### Observabilidad con OpenTelemetry · `opentelemetry`
- **Disparadores:** producción; varios servicios; "saber por qué está lento".
- **Qué agrega:** trazas, métricas y logs exportados (Azure Monitor, Grafana, Seq…).
- **Paquetes:** `OpenTelemetry.Extensions.Hosting`, instrumentaciones de AspNetCore, Http y EF Core.
- **Referencia:** https://learn.microsoft.com/dotnet/core/diagnostics/observability-with-otel

### Health checks · `health-checks`
- **Disparadores:** contenedores, Kubernetes, Azure App Service o cualquier balanceador.
- **Qué agrega:** `/health/live` y `/health/ready`, con chequeo de base de datos.
- **Paquetes:** `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore`.
- **Referencia:** https://learn.microsoft.com/aspnet/core/host-and-deploy/health-checks

### .NET Aspire (desarrollo local) · `aspire`
- **Disparadores:** el sitio depende de SQL Server o PostgreSQL, Redis u otros servicios; se quiere un panel local de logs y trazas.
- **Qué agrega:** AppHost que levanta las dependencias en contenedores y un dashboard de observabilidad.
- **Paquetes:** plantillas y paquetes de Aspire.
- **Referencia:** https://learn.microsoft.com/dotnet/aspire/get-started/aspire-overview

### Feature flags · `feature-flags`
- **Disparadores:** lanzamientos graduales; funciones por cliente; apagar algo sin redeploy.
- **Qué agrega:** `IFeatureManager`, `[FeatureGate]` en la clase de la página y el tag helper `<feature>` en las vistas.
- **Paquetes:** `Microsoft.FeatureManagement.AspNetCore`.
- **Referencia:** https://learn.microsoft.com/azure/azure-app-configuration/feature-management-dotnet-reference

### Localización (varios idiomas) · `localization`
- **Disparadores:** usuarios en varios idiomas.
- **Qué agrega:** textos de las vistas con `IViewLocalizer`, mensajes de `{Entity}Errors` y validaciones en `.resx`, varias culturas en `RequestLocalization` con selector de idioma (cookie). Ojo con la validación de cliente en culturas de coma decimal (`standards/15`).
- **Paquetes:** ninguno.
- **Referencia:** https://learn.microsoft.com/aspnet/core/fundamentals/localization

---

## Combinaciones frecuentes
| Si el proyecto es… | Sugerir |
|---|---|
| Sitio público | Output caching, analítica web, compresión, Nginx/Caddy si es servidor propio |
| Panel administrativo interno | htmx, exportación, auditoría detallada, QR de 2FA |
| Servidor propio (Linux/VM) | Nginx (o Caddy), Data Protection persistente, observabilidad |
| Con pagos | Idempotency keys, webhooks, outbox, auditoría detallada |
| SaaS | Multi-tenant, feature flags, Data Protection persistente |
| Con archivos | Almacenamiento de archivos, límites de tamaño, jobs para procesarlos |
| Datos sensibles (salud, finanzas) | Auditoría detallada, Key Vault, revisión de seguridad temprana |
