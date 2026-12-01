# Autorización por permisos

> **Aplica a:** Solo con seguridad (`--security true`)  
> **Propósito:** Roles, catálogo de permisos, `HasPermission` en las páginas y convenciones de carpetas.  
> **Código:** [`Permissions.cs`](../templates/web/src/KitWeb.Web/Application/Common/Security/Permissions.cs) · [`PermissionAuthorization.cs`](../templates/web/src/KitWeb.Web/Web/Authorization/PermissionAuthorization.cs) · [`WebExtensions.cs`](../templates/web/src/KitWeb.Web/Extensions/WebExtensions.cs)

## Cómo fluye
1. Un permiso es un claim `permission` asociado a un **rol** (tabla `AspNetRoleClaims`).
2. Al iniciar sesión, Identity mete en la cookie los roles del usuario y los permisos de esos roles.
3. `[HasPermission(Permissions.{Entities}.Read)]` pide la política `permission:{entities}.read`; `PermissionPolicyProvider` la crea al vuelo y valida el claim. El rol `Admin` pasa todas.
4. Los cambios de roles o permisos llegan a la cookie en la siguiente revalidación (máximo `Security:StampValidationMinutes`). Para efecto inmediato sobre un usuario: "Cerrar sus sesiones" en `/Admin/Users/Edit`.
5. Sin sesión → redirección a `/Account/Login?ReturnUrl=…`. Con sesión pero sin permiso → `/Account/AccessDenied`.

## Convenciones de carpetas (`AddWebUi`)
- `AuthorizeFolder("/")`: **todo el sitio exige sesión** por defecto.
- Anónimo explícito: `/Index`, `/Error`, `/Status` y la carpeta `/Account` (salvo `/Account/Manage`, que exige sesión).
- Una página pública nueva (landing, contacto…) se declara con `[AllowAnonymous]` en su clase o en las convenciones, y se registra en un ADR si expone datos.

## Catálogo
- `AppRoles`: `Admin` y `User` son roles de sistema (no se renombran ni eliminan).
- `Permissions`: una clase anidada por recurso con constantes `Read`, `Write`, `Delete` (o las que pida el dominio). `Permissions.All` las descubre por reflexión y alimenta la pantalla de roles.
- `Permissions.DefaultUserPermissions`: lo que recibe el rol `User` al crearse. Completar según el dominio.

## Por entidad nueva
`dotnet new kitweb-entity` deja en el comentario **REGISTRO** de `{Entity}.cs` la clase a pegar en `Permissions.cs`:
```csharp
public static class Invoices { public const string Read = "invoices.read"; public const string Write = "invoices.write"; public const string Delete = "invoices.delete"; }
```
Las páginas generadas ya la usan: `Index` y `Details` piden `Read`; `Create` y `Edit`, `Write`; `Delete`, `Delete`. Después, decidir con el usuario si `User` recibe alguno (agregarlo a `DefaultUserPermissions`) y actualizar `docs/07-permissions-matrix.md`.

## Reglas
- `[HasPermission]` va en la **clase del PageModel**. Razor Pages **ignora** los atributos de autorización en `OnGet`/`OnPost`: ponerlos ahí no protege nada (`ArchitectureTests` lo detecta).
- Por eso lectura y escritura van en **páginas distintas** (Details vs Edit). Un handler extra en una página de lectura (`OnPostAlgoAsync`) heredaría el permiso de lectura: muévelo a una página de escritura.
- Autorizar por **permiso**, nunca por nombre de rol en el código (`[Authorize(Roles = "...")]` está prohibido).
- Toda página fuera de `Account/` lleva `[HasPermission]` (o `[AllowAnonymous]` explícito y justificado): `ArchitectureTests.BusinessPages_DeclarePermission`.
- Mostrar u ocultar botones con `ICurrentUserService.HasPermission(...)` es solo comodidad: la protección real es el atributo de la página destino.
- Si el recurso tiene dueño, el permiso no basta: el filtro por dueño va en la spec (OWASP A01, `standards/09`).
