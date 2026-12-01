# Flujo: security-review (revisión de seguridad)

## Objetivo
Detectar vulnerabilidades y desvíos del baseline de seguridad en un cambio, un módulo o el sitio completo. **Solo lectura.**

## Cuándo usarlo
- Cambios en autenticación, permisos, páginas públicas, datos personales, archivos, JavaScript propio o integraciones.
- Antes de salir a producción y de forma periódica.

## Roles
**security-reviewer**.

## Archivos a leer
`docs/00-MASTER_CONTEXT.md` (perfil), `standards/09-security-baseline.md`; `[SEC]` `standards/05-authentication.md`, `standards/06-authorization-permissions.md`, `docs/07-permissions-matrix.md`; el código bajo revisión.

## Pasos
1. **Alcance**: listar las páginas y componentes a revisar (PageModels, vistas, services, configuración, `Program.cs`).
2. **Autorización por función** (A01): cada página tiene `[HasPermission]` **en la clase** con el permiso correcto según `docs/07`, y ningún handler de escritura vive en una página de lectura `[SEC]`. Sin seguridad: cada escritura es pública por decisión documentada o está protegida con API key.
3. **Autorización por objeto** (A01): si el recurso tiene dueño, el filtro está en la spec. Probar mentalmente cambiar el id por uno ajeno.
4. **Overposting** (A04): formularios `Input` sin campos controlados por el servidor; nada de `[BindProperty]` sobre entidades; DTOs sin datos internos.
5. **Consumo de recursos**: paginación, `MaxPageSize`, límites de tamaño, rate limiting.
6. **Autenticación** (A07) `[SEC]`: lockout, 2FA, cookies (`Secure`, `HttpOnly`, `SameSite`), `returnUrl` local, enlaces de email con `App:BaseUrl` y respuestas genéricas sin revelar si existen usuarios.
7. **Configuración** (A05) e **inyección** (A03): HTTPS/HSTS, CSP sin excepciones no documentadas, antiforgery activo, `/Error` sin detalles, sin `Html.Raw` con datos del usuario, sin scripts inline.
8. **Secretos y datos sensibles**: nada en el código, en `appsettings*.json` ni en logs.
9. **SSRF y terceros** (A10): URLs externas en lista blanca; respuestas de terceros validadas; `HttpClient` con timeout.
10. **Dependencias**: `dotnet list package --vulnerable --include-transitive`.
11. **Reporte**.

## Formato del reporte
Por severidad (Crítica / Alta / Media / Baja). Cada hallazgo: `archivo:línea`, escenario de ataque concreto, impacto, corrección sugerida y referencia (OWASP Top 10 o standard). Cerrar con un resumen: total por severidad y si bloquea el despliegue (cualquier Crítica o Alta bloquea).

## Reglas
- No modificar archivos.
- Desvíos del baseline solo con un ADR aceptado; si no lo hay, es un hallazgo.

## Definition of Done
- [ ] Checklist por página de `standards/09` aplicado a todo el alcance.
- [ ] Dependencias revisadas.
- [ ] Reporte entregado con veredicto de despliegue.
