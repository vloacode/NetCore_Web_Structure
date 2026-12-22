# Baseline de seguridad

> **Aplica a:** Todos los perfiles. Es obligatorio también en el sitio público (sin Identity).  
> **Propósito:** Protecciones mínimas de cualquier sitio del kit: OWASP Top 10, CSP, antiforgery, cookies, límites, Data Protection y secretos.  
> **Código:** [`SecurityHeadersMiddleware.cs`](../templates/web/src/KitWeb.Web/Web/Middleware/SecurityHeadersMiddleware.cs) · [`WebExtensions.cs`](../templates/web/src/KitWeb.Web/Extensions/WebExtensions.cs) · [`PersistenceExtensions.cs`](../templates/web/src/KitWeb.Web/Extensions/PersistenceExtensions.cs)

## OWASP Top 10 (2021) → cómo lo cubre el kit

| Riesgo | Protección en el kit | Qué debe hacer la IA en cada página |
|---|---|---|
| **A01** Control de acceso roto | `AuthorizeFolder("/")`, `[HasPermission]` en la clase, specs por dueño `[SEC]` | Permiso en cada página; si un registro "pertenece" a alguien, filtrar por dueño **en la spec** y devolver NotFound si no es suyo |
| **A02** Fallas criptográficas | HTTPS + HSTS, cookies `Secure`, hash de contraseñas de Identity, Data Protection persistida | Nunca guardar secretos en claro; nada de algoritmos propios |
| **A03** Inyección (SQL, HTML) | EF Core parametrizado, Razor codifica la salida, CSP sin inline | Nunca `Html.Raw` con datos del usuario; SQL crudo solo `FromSqlInterpolated` |
| **A04** Diseño inseguro | Formularios dedicados (`Input`), PRG, servicios con `Result` | Nunca `[BindProperty]` sobre entidades EF ni `[BindProperties]` |
| **A05** Configuración insegura | Headers, `/Error` sin detalles, DeveloperExceptionPage solo en Development | No exponer detalles de excepciones ni páginas de diagnóstico |
| **A06** Componentes vulnerables | `dotnet list package --vulnerable` en CI, Bootstrap/jQuery versionados en `wwwroot/lib` | Actualizar librerías JS con su LICENSE; nada de CDN |
| **A07** Fallas de autenticación | Identity, lockout, 2FA, respuestas genéricas, rate limit en cuenta `[SEC]` | No inventar esquemas propios de login |
| **A08** Integridad de datos | Antiforgery en todo POST, concurrencia con `RowVersion` | No desactivar antiforgery |
| **A09** Registro y monitoreo | Bitácora de seguridad `[SEC]`, OpenTelemetry, trace id | Registrar eventos de seguridad nuevos con `ISecurityAuditLog` |
| **A10** SSRF | — | Nunca hacer `HttpClient` a URLs que vengan del usuario sin lista blanca |

Referencia: https://owasp.org/Top10/

## Content-Security-Policy y headers
`UseSecurityHeaders()` envía en cada respuesta:
```
Content-Security-Policy: default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; font-src 'self';
                         connect-src 'self'; form-action 'self'; frame-ancestors 'none'; base-uri 'self'; object-src 'none'
X-Content-Type-Options: nosniff · X-Frame-Options: DENY · Referrer-Policy: strict-origin-when-cross-origin
Cross-Origin-Opener-Policy: same-origin · Permissions-Policy: camera=(), microphone=(), geolocation=()
```
Consecuencias para las vistas (`standards/15`):
- **Sin `<script>` inline ni `onclick=""`**: todo JS en `wwwroot/js/*.js`, conectado con `addEventListener` y atributos `data-*`.
- **Sin `style=""` ni `<style>`**: clases de Bootstrap o de `wwwroot/css/site.css`. (Cambiar estilos desde JS con `element.style` sí funciona.)
- **Sin CDN**: Bootstrap y jQuery viven en `wwwroot/lib` (con su LICENSE). Una librería nueva se copia ahí.
- Abrir una excepción (un mapa externo, analítica, fuentes de Google) = agregar **solo** ese origen a la directiva que corresponda, con ADR.

## Antiforgery
- Razor Pages valida el token en todo POST; el tag helper `<form method="post">` lo agrega solo. Un POST sin token responde 400.
- Cookie `__Host-KitWeb.Antiforgery`: `Secure`, `SameSite=Strict`, `HttpOnly`.
- Cerrar sesión, borrar y cualquier acción con efecto: **siempre POST**, nunca un enlace GET.

## Cookies
| Cookie | Flags |
|---|---|
| Sesión de Identity `[SEC]` | `__Host-` · `Secure` · `HttpOnly` · `SameSite=Lax` · 8 h deslizantes · revalidación cada 5 min |
| 2FA pendiente / "recordar este equipo" `[SEC]` | `Secure` (todas las de Identity, `PostConfigureAll`) |
| Antiforgery | `__Host-` · `Secure` · `HttpOnly` · `SameSite=Strict` |
| TempData (mensajes) | Cifrada con Data Protection, `HttpOnly` |

Nombres y política salen de [`SiteCookies`](../templates/web/src/KitWeb.Web/Web/SiteCookies.cs). `Secure` obliga a HTTPS: el servidor rechaza generar el token antiforgery en un request HTTP (error 500). En desarrollo, el perfil `https` de `launchSettings.json`.
- **Probar por HTTP sin certificado** (el `docker-compose.yml` en `http://localhost:8080`): `Cookies:AllowHttp = true` quita el prefijo `__Host-` y deja las cookies con `SameAsRequest`. Solo en Development: en otro entorno el sitio **no arranca** (`SiteCookies.EnsureAllowed`).
- Detrás de un proxy que termina TLS, no se usa `AllowHttp`: se activa `ReverseProxy:Enabled` para que el sitio vea el esquema HTTPS real (`standards/13a`).

## Llaves de Data Protection (todos los perfiles)
Data Protection cifra la cookie de sesión, el token antiforgery, TempData y los enlaces de email. La plantilla guarda las llaves en la BD (`DataProtectionKeys`, `PersistKeysToDbContext`, `SetApplicationName`): sin eso, **cada reinicio o cada réplica desloguea a todos** y los formularios abiertos fallan con 400. **Cifradas en reposo** con el certificado de `DataProtection:*` (`ProtectKeysFromConfiguration`); con seguridad es obligatorio fuera de desarrollo. Con Key Vault (`key-vault` en el catálogo), reemplazar esa llamada.

Para generar el certificado (la vigencia no caduca las llaves, pero conviene rotarlo):
```bash
openssl req -x509 -newkey rsa:3072 -nodes -days 1825 -subj "/CN=dataprotection" -keyout dp.key -out dp.crt
openssl pkcs12 -export -inkey dp.key -in dp.crt -out dp.pfx     # pide la clave: DataProtection:CertificatePassword
base64 -w0 dp.pfx                                               # para DataProtection:CertificateBase64
```
Guardar una copia del `.pfx` fuera del servidor: sin él, las llaves cifradas no se pueden leer.

## Límites
- **Body:** 10 MB global en Kestrel. Páginas con archivos: `[RequestSizeLimit(n)]` en la clase, con el valor justo.
- **Paginación:** `PaginationParams.MaxPageSize = 100`. Nunca pintar tablas completas que crecen.
- **Tiempo por request:** 30 s por defecto (`RequestTimeouts:DefaultSeconds`) → 504.
- **Rate limiting:** global (`RateLimiting:GlobalPermitLimit`, 300/min) **por usuario** con sesión y **por IP** sin sesión; los archivos reales de `wwwroot` no cuentan (una ruta inexistente con extensión sí). Estricto en los formularios de cuenta (`RateLimiting:AccountPermitLimit`, 10 POST/min por IP, ventana deslizante) `[SEC]`. Toda clave por IP usa `ClientIpPartition.GetKey` (IPv6 agrupado por /64). Con proxy o balanceador, activar `ReverseProxy:Enabled` con los proxies conocidos (`standards/13a`) para usar la IP real.
- **Timeouts:** `HttpClient` a terceros siempre con timeout (`standards/11`).

## Arranque seguro (`ProductionReadiness`)
Fuera de `Development` y `Testing`, la aplicación **no arranca** si queda una configuración de desarrollo, y el mensaje lista todo lo que falta:
| Clave | Qué exige |
|---|---|
| `AllowedHosts` | Los dominios reales (no vacío ni `*`), por ejemplo `midominio.com;localhost`. `localhost` lo usa el healthcheck del contenedor; una sonda que llama por IP debe enviar un `Host` permitido |
| `IEmailSender` `[SEC]` | Un envío real: `LoggingEmailSender` deja en el log los enlaces con token |
| `DataProtection:CertificatePath` o `CertificateBase64` (+ `CertificatePassword`) `[SEC]` | Certificado que cifra las llaves guardadas en la BD |

## Secretos
- Desarrollo: `dotnet user-secrets` (o `appsettings.Development.local.json`, ignorado por git). Producción: variables de entorno o Azure Key Vault.
- Nunca en `appsettings*.json`, en el código, en logs ni en mensajes de error.
- Variables de entorno con doble guion bajo: `ConnectionStrings__Default`, `Seed__AdminPassword`.

## Emails
- `--email log` (por defecto): el email se escribe en el log. Solo para desarrollo (con seguridad, no arranca en producción).
- `--email smtp`: `SmtpEmailSender` con MailKit (STARTTLS en el 587). `Smtp:Password` en secretos. En desarrollo, `docker-compose` levanta **Mailpit** (bandeja web en `http://localhost:8025`) y `appsettings.Development.json` apunta a él.
- Los enlaces se arman con `App:BaseUrl`, nunca con el Host del request (`standards/05`).
- El envío va por una cola en memoria (`QueuedEmailSender` → `EmailDispatcher`): el request no espera al servidor de correo, así su duración no delata si el email existe.
- Un fallo de envío se registra y no hace fallar la operación. Si un email no puede perderse, usar outbox.

## Datos sensibles
- **Nunca loguear**: contraseñas, tokens (reset, confirmación, 2FA), códigos de recuperación, números de tarjeta, documentos de identidad.
- `autocomplete` correcto en los formularios (`current-password`, `new-password`, `one-time-code`); los `<input type="password">` nunca se re-pintan con valor.
- Datos personales: solo los necesarios. Decisiones de retención en `docs/04-non-functional-requirements.md`.

## Dependencias
```bash
dotnet list package --vulnerable --include-transitive
dotnet list package --outdated
```
Correr ambos en CI (`standards/13`). La CI generada también busca secretos en el historial (gitleaks) y analiza el código con CodeQL (gratis en repos públicos; en privados requiere GitHub Code Security y la variable `CODEQL_ENABLED=true`). Las reglas de seguridad del compilador (`AnalysisModeSecurity=All`) corren en cada build. Un paquete con vulnerabilidad alta o crítica bloquea el merge. Las librerías de `wwwroot/lib` se revisan a mano en cada versión del kit.

## Checklist de seguridad por página
- [ ] Con seguridad: `[HasPermission]` en la clase (lectura y escritura en páginas distintas). Sin seguridad: escritura aprobada explícitamente como pública.
- [ ] Si el registro tiene dueño, el filtro por dueño está en la spec.
- [ ] Formulario `Input` dedicado validado con FluentValidation; a la vista solo llegan DTOs.
- [ ] POST con antiforgery y PRG; nada destructivo por GET.
- [ ] Sin scripts inline, `style=""`, `Html.Raw` con datos del usuario ni recursos externos.
- [ ] Listas paginadas; archivos con límite de tamaño y tipo validado.
- [ ] Sin datos sensibles en logs ni en mensajes de error.
