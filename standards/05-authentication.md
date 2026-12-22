# Autenticación: Identity local con cookie

> **Aplica a:** Solo con seguridad (`--security true`)  
> **Propósito:** Páginas de cuenta, sesión con cookie, 2FA, piezas y reglas. Permisos: `standards/06`. Cookies y CSP: `standards/09`.  
> **Código:** [`Infrastructure/Identity/`](../templates/web/src/KitWeb.Web/Infrastructure/Identity/) · [`Application/Features/Auth/`](../templates/web/src/KitWeb.Web/Application/Features/Auth/) · [`Pages/Account/`](../templates/web/src/KitWeb.Web/Pages/Account/) · [`Pages/Admin/`](../templates/web/src/KitWeb.Web/Pages/Admin/) · [`Extensions/SecurityExtensions.cs`](../templates/web/src/KitWeb.Web/Extensions/SecurityExtensions.cs)

El módulo viene **completo** en la plantilla, en español y sin el paquete Identity UI (páginas propias: control del texto, del estilo y de la CSP). En un proyecto normal no se reescribe: se configura y, si hace falta, se extiende (por ejemplo, campos nuevos en `AppUser`).

## Páginas

| Página | Acceso | Qué hace |
|---|---|---|
| `/Account/Login` | Anónimo | Email + contraseña con lockout. Si el usuario tiene 2FA, sigue a `LoginWith2fa`. Respeta `returnUrl` solo si es local. |
| `/Account/LoginWith2fa` · `/LoginWithRecoveryCode` | Anónimo (con 2FA pendiente) | Código TOTP (opción "no volver a pedirlo en este equipo") o código de recuperación. |
| `/Account/Logout` | Usuario | Cierra la sesión. Solo por POST con antiforgery. |
| `/Account/Register` → `/RegisterConfirmation` | Anónimo | Crea usuario (rol `User`) y envía confirmación. No revela si el email ya existe. Borrarla si el registro no es público (ADR). |
| `/Account/ConfirmEmail` · `/ResendEmailConfirmation` | Anónimo | Confirma el email / reenvía el enlace (misma respuesta exista o no). |
| `/Account/ForgotPassword` → `/ResetPassword` | Anónimo | Enlace por email (3 horas) y contraseña nueva. Desbloquea la cuenta y confirma el email. |
| `/Account/ConfirmEmailChange` | Anónimo | Aplica el cambio de email pedido desde `Manage/Email`. |
| `/Account/AccessDenied` | Anónimo | Destino de un 403 (usuario sin el permiso). |
| `/Account/Manage` (Index, Email, ChangePassword, TwoFactor, EnableAuthenticator, RecoveryCodes) | Usuario | Perfil, cambio de email y contraseña, cerrar las demás sesiones, 2FA con clave/enlace `otpauth://` y códigos de recuperación. |
| `/Admin/Users` (Index, Create, Details, Edit) | `users.read` / `users.manage` | Listado con filtros, alta (el usuario define su contraseña por email), roles, bloquear, desactivar, enviar reset, cerrar sesiones. |
| `/Admin/Roles` (Index, Create, Edit) | `roles.read` / `roles.manage` | Roles y sus permisos (los de sistema no se renombran ni eliminan). |
| `/Admin/SecurityEvents` | `audit.read` | Bitácora de seguridad con filtros por tipo y fechas. |

## Sesión
- Cookie de Identity `__Host-KitWeb.Auth`: `HttpOnly`, `Secure`, `SameSite=Lax`, 8 horas con expiración deslizante. "Mantener la sesión" la hace persistente.
- Lleva los roles y los permisos (claims `permission` de los roles). **Cada `Security:StampValidationMinutes` (5)** se revalida contra la BD: si el *security stamp* cambió, la sesión cae; si no, se recargan roles y permisos.
- Cambian el security stamp (y cierran las demás sesiones): cambiar o resetear la contraseña, cambiar el email, activar/desactivar 2FA, "cerrar las demás sesiones", y que un admin bloquee, desactive o cierre las sesiones del usuario. El navegador que hizo el cambio sigue con sesión (`RefreshSignInAsync`).
- `AppSignInManager` impide iniciar sesión a un usuario desactivado (`AppUser.IsActive = false`), además de lo estándar (email confirmado, lockout).

## Piezas

| Pieza | Responsabilidad |
|---|---|
| `AppUser`, `AppRole` (`IdentityEntities.cs`) | Usuario y rol con la llave del proyecto (`EntityKey`), nombre, estado activo, último ingreso; rol con descripción |
| `AppUrlOptions`, `SeedOptions` (`Options.cs`) | `App:BaseUrl` (enlaces de los emails), `App:AppName` (apps autenticadoras), admin inicial |
| `AppSignInManager` | SignInManager con la regla de usuario activo |
| `AuthService` (`IAuthService`) | Login, 2FA, logout, registro, confirmación, recuperación, cambio de email |
| `AccountService` (`IAccountService`) | Perfil, contraseña, email, sesiones y 2FA del usuario actual |
| `UserAdminService`, `RoleService` | Administración; devuelven `Result` |
| `CurrentUserService` | `UserId`, email y permisos del request (lo usan la auditoría y el menú) |
| `AccountEmails` | Arma los enlaces con `App:BaseUrl` y envía con `IEmailSender` |
| `DatabaseSeeder` | Idempotente: roles de sistema, permisos y admin inicial (`Seed:*`) |
| `SecurityAuditLog` (`ISecurityAuditLog`) | Bitácora en la tabla `SecurityEvents`: quién, a quién, qué, cuándo y desde qué IP |
| `SecurityCleanupJob` | Una vez al día borra los eventos más viejos que `SecurityAudit:RetentionDays` (365) |

## Reglas
1. Identity **local** con cookie (`AddIdentity` + `AppSignInManager`), sin proveedores externos. Email confirmado obligatorio para iniciar sesión.
2. Política de contraseñas: mínimo 8, dígito, minúscula, mayúscula, símbolo, 4 caracteres únicos. Lockout: 5 intentos, 15 min (también para el código de 2FA).
3. Respuestas que no revelan si un email existe (login, registro, reenvío, recuperación): mismo mensaje y mismo trabajo en ambos casos (`DecoyPassword`, emails en cola) y una duración mínima común (`ResponseTimeFloor`, 500 ms). Una **cuenta bloqueada** responde igual que una contraseña incorrecta y el dueño recibe un aviso por email. El motivo de un rechazo (email sin confirmar, cuenta desactivada) solo se dice a quien sabe la contraseña.
4. Los enlaces de los emails usan `App:BaseUrl`, **nunca** el Host del request (un Host falso envenenaría el enlace de recuperación).
5. `returnUrl` solo si es local (`LocalUrlOrHome`): nada de redirecciones abiertas.
6. Las páginas de cuenta solo llaman a `IAuthService` / `IAccountService`; ningún `PageModel` usa `UserManager` ni `SignInManager` directamente.
7. `Seed:AdminPassword` solo en user-secrets o variables de entorno.
8. Login, 2FA, registro, recuperación y reenvío usan la política de rate limit `account-forms` (10 POST/min por IP con ventana deslizante, `RateLimiting:AccountPermitLimit`).
9. Un campo nuevo del usuario: propiedad en `AppUser` + formulario/validador en `AuthContracts`/`AuthValidators` + página + migración.
10. Emails reales: generar con `--email smtp` (MailKit) o registrar otro `IEmailSender` (SendGrid, SES…) en `PersistenceExtensions` con un ADR.
11. **Bitácora de seguridad**: todo evento de seguridad nuevo se escribe con `audit.WriteAsync(SecurityEventTypes.X, userId, detalles)`, después de que la acción tuvo éxito. Nunca contraseñas, tokens ni códigos en `details`.
12. El QR de 2FA no viene incluido (la clave y el enlace `otpauth://` bastan). Para mostrarlo, agregar una librería JS **local** (sin CDN, por la CSP) y registrar la decisión.
13. **Administradores con 2FA** (`Security:RequireAdminTwoFactor`, `true` salvo en Development): sin 2FA, el rol `Admin` no pasa ningún `[HasPermission]`; su cuenta (`/Account/Manage`) sigue disponible para activarla. `/Account/AccessDenied` enlaza a la página para activarla.
14. Restablecer la contraseña libera el bloqueo automático por intentos, **nunca** el que puso un administrador.

## Bitácora de seguridad (`/Admin/SecurityEvents`, permiso `audit.read`)
| Evento | Cuándo |
|---|---|
| `login.succeeded` / `login.failed` / `login.blocked` | Login correcto, fallido (email inexistente o contraseña incorrecta) o sobre una cuenta bloqueada |
| `account.locked`, `login.2fa_failed` | Bloqueo automático por intentos; código de 2FA incorrecto |
| `sessions.revoked` | El usuario cerró sus otras sesiones o un admin cerró las suyas |
| `password.changed`, `password.reset`, `email.changed`, `2fa.enabled`, `2fa.disabled` | Cambios en la cuenta |
| `user.locked`, `user.unlocked`, `user.activated`, `user.deactivated`, `user.roles_changed` | Acciones de un administrador sobre un usuario (`actorId` = el admin) |
| `role.permissions_changed`, `role.deleted` | Cambios en roles |

La escritura usa su propio `DbContext`: el evento queda aunque la operación haga rollback, y un fallo al escribir solo deja un warning (nunca tumba el request).
