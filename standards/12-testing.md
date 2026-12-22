# Testing

> **Aplica a:** Todos los perfiles (casos de Auth solo con seguridad)  
> **Propósito:** Estrategia de pruebas, proyectos, paquetes, fixtures y casos mínimos.  
> Índice general: `standards/00-INDEX.md`

## Estrategia

| Tipo | Qué prueba | Base de datos | Proyecto |
|---|---|---|---|
| **Unit** | Validadores, `Result`, `PredicateBuilder`, mapeos, lógica pura de dominio | Ninguna | `tests/{Project}.UnitTests` |
| **Integration (services)** | Services con `UnitOfWork` real: reglas, duplicados, concurrencia, soft delete, transacciones | **El motor real del perfil** (Testcontainers: SQL Server o PostgreSQL) | `tests/{Project}.IntegrationTests` |
| **Integration (páginas)** | Páginas reales por HTTP: GET del formulario, POST con su token antiforgery, redirecciones (PRG), mensajes de error, permisos | El motor real del perfil (Testcontainers) | `tests/{Project}.IntegrationTests` |
| **E2E (opcional)** | JavaScript del navegador, flujos largos | El motor real | Playwright, solo si el proyecto tiene JS propio que lo justifique (ADR) |

> ⚠️ **No usar SQLite ni el proveedor InMemory para probar services.** El modelo usa índices filtrados, collations y tipos propios de cada motor, y esos proveedores no se comportan igual: los tests pasarían o fallarían por razones falsas.

## Proyecto de tests
La plantilla crea `tests/{Project}.IntegrationTests` (xUnit v3 + Microsoft.Testing.Platform, `Microsoft.AspNetCore.Mvc.Testing`, Testcontainers del motor, Respawn, **AngleSharp**, Shouldly) con `WebFactory`, `HtmlClient`, `HealthTests`, `ArchitectureTests` y, con seguridad, `TestUsers`, `AccountTests`, `AdminTests` y `SecurityAuditTests`. `kitweb-entity` agrega `{Entities}PagesTests.cs` por entidad.

Si hace falta un proyecto de unit tests (validadores, lógica pura):
```bash
dotnet new install xunit.v3.templates                                   # plantillas oficiales de xUnit v3 (una vez)
dotnet new xunit3 -n {Project}.UnitTests -o tests/{Project}.UnitTests
dotnet sln add tests/{Project}.UnitTests
dotnet add tests/{Project}.UnitTests reference src/{Project}.Web
```
Con `<OutputType>Exe</OutputType>`, sin `Version` en los `PackageReference` (gestión central) y sin `coverlet.collector`.

- Aserciones: **Shouldly** o las de xUnit. Evitar FluentAssertions 8+, que cambió a licencia comercial.
- Dobles de prueba para dependencias externas (email, HTTP): **NSubstitute**. No se "mockean" `IRepository` ni `IUnitOfWork`; se usa la BD real.
- Requiere **Docker** en la máquina y en CI para Testcontainers.
- `global.json` con `"test": { "runner": "Microsoft.Testing.Platform" }` y `tests/.editorconfig` con las reglas de tests (`standards/14`).

## Fixture — `tests/{Project}.IntegrationTests/WebFactory.cs`
→ Código: [`templates/web/tests/KitWeb.IntegrationTests/WebFactory.cs`](../templates/web/tests/KitWeb.IntegrationTests/WebFactory.cs)
- Un contenedor del motor para toda la colección; Respawn limpia la BD antes de cada test (sin tocar migraciones, llaves de Data Protection ni roles sembrados).
- `CreateBrowser()`: cliente **HTTPS** (las cookies son `Secure`) que guarda cookies y **no sigue redirecciones**, para comprobar el PRG.
- `Emails` (`CapturingEmailSender`): los emails "enviados" quedan en memoria; `SentEmail.Link` da el enlace para seguir el flujo (confirmación, reset).
- `QueryAsync` / `SeedAsync`: leer o sembrar con el `DbContext` real (interceptor incluido).
> Escrito para **xUnit v3** (`IAsyncLifetime` con `ValueTask`). Si la API de Testcontainers o Respawn cambia en una versión nueva, ajustar a la versión instalada.

## Navegar como un navegador — `HtmlClient.cs`
→ Código: [`templates/web/tests/KitWeb.IntegrationTests/HtmlClient.cs`](../templates/web/tests/KitWeb.IntegrationTests/HtmlClient.cs)
- `SubmitFormAsync(url, campos)`: abre la página, toma el formulario POST de `<main>` con su `__RequestVerificationToken`, sus campos ocultos, los prellenados y los `<select>`, y lo envía con los campos indicados.
- `GetDocumentAsync(url)`: HTML parseado con AngleSharp para buscar por selector CSS.
- `ShouldRedirectTo(...)` (éxito, PRG) y `ShouldShowErrorAsync(mensaje)` (200 con el error en el resumen o junto al campo).

## Sesión en los tests (con seguridad) — `TestUsers.cs`
→ Código: [`templates/web/tests/KitWeb.IntegrationTests/TestUsers.cs`](../templates/web/tests/KitWeb.IntegrationTests/TestUsers.cs)
`CreateAdminBrowserAsync()` inicia sesión por el formulario real; `CreateUserBrowserAsync()` crea un usuario confirmado con el rol `User`. Para probar un permiso concreto, crear un rol con ese permiso y un usuario en él.

## Tests por entidad — `{Entities}PagesTests.cs` (los genera `kitweb-entity`)
→ Código: [`templates/webentity/tests/KitWeb.IntegrationTests/KitEntitiesPagesTests.cs`](../templates/webentity/tests/KitWeb.IntegrationTests/KitEntitiesPagesTests.cs)

## Tests de arquitectura — [`ArchitectureTests.cs`](../templates/web/tests/KitWeb.IntegrationTests/ArchitectureTests.cs)
Comprueban las reglas de oro sobre el código real, sin base de datos: ningún `PageModel` recibe `DbContext`/`IUnitOfWork`/repositorios, cada `*Service` de `Features/` con su `I*Service`, métodos de service que devuelven `Task<Result>`, cada entidad con `DbSet` y configuración EF, ningún atributo de autorización en `OnGet`/`OnPost` y, con seguridad, cada página fuera de `Account/` con `[HasPermission]` o `[AllowAnonymous]`. **No se desactivan**: si fallan, se corrige el código (o se registra un ADR y se ajusta la regla).

Además: ningún service de `Features/` recibe un `DbContext`, sus métodos reciben `CancellationToken` y sus contratos no exponen entidades. **`LayerDependencyTests.cs`** lee el código fuente y comprueba la dirección entre capas (`standards/01`), que no haya SQL crudo sin parámetros y que la hora venga de `TimeProvider`. Si una regla estorba en un caso real, se cambia el código o la regla con un ADR; no se borra el test.

## Convenciones
- Nombre: `Accion_Escenario_ResultadoEsperado` (`Create_WithDuplicateCode_ShowsConflict`).
- Estructura Arrange / Act / Assert, separada por líneas en blanco.
- Un comportamiento por test. Sin lógica (`if`, bucles) dentro del test.
- Datos de prueba creados en el propio test o con helpers `Seed*Async`. Nunca depender del orden de ejecución.
- Fechas controladas con `FakeTimeProvider` cuando la lógica depende del tiempo.

## Casos mínimos por entidad de negocio
- [ ] Crear válido → redirige a Details y queda en BD.
- [ ] Crear inválido → 200 con el mensaje junto al campo y nada en BD.
- [ ] Duplicado → 200 con el mensaje de conflicto.
- [ ] FK inexistente → mensaje de validación.
- [ ] Details inexistente → 404.
- [ ] Listado: búsqueda y filtros, orden estable, paginación.
- [ ] Editar con `RowVersion` vieja → mensaje de concurrencia.
- [ ] Eliminar → redirige a Index; la fila sigue en BD con `IsDeleted = 1` y no aparece en la lista.
- [ ] `[SEC]` Sin sesión → login; sin permiso → AccessDenied; con permiso → OK.

## Casos mínimos de Auth `[SEC]`
- Login correcto (respeta `returnUrl` local, ignora uno externo), incorrecto y lockout al 5.º intento.
- POST sin token antiforgery → 400.
- Registro → email de confirmación → login; sin confirmar, el login lo explica.
- Recuperación: el email llega solo si la cuenta existe; el enlace permite la contraseña nueva.
- Página con permiso: login sin sesión, AccessDenied sin el permiso, 200 con el permiso y como Admin.
- Usuario desactivado o bloqueado: no puede iniciar sesión.
- 2FA (si el proyecto la usa de verdad): activar con el código de `AuthenticatorTokenProvider` y login en dos pasos.

## Comandos
```bash
dotnet test
dotnet test --filter-class "*{Entities}PagesTests"
dotnet test --filter-method "*RedirectsToLogin"
dotnet test --coverage --coverage-output-format cobertura
```
