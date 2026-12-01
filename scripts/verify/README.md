# Verificación de las plantillas

Estas herramientas comprueban que **las plantillas `dotnet new` del kit** (`templates/web` → `kitweb`, `templates/webentity` → `kitweb-entity`) generan proyectos que compilan y funcionan en la matriz **perfil** (con seguridad / sitio público) × **motor** (SQL Server / PostgreSQL), con la versión de .NET que se indique. Se usan al modificar el kit, no en los proyectos.

## Qué hace `verify-template.py`
1. Instala las dos plantillas en un *hive* propio (`.verify/hive`): no toca las plantillas instaladas del usuario.
2. Por cada combinación, en `.verify/<combinación>/` (ignorada por git):
   - `dotnet new kitweb` con las opciones del perfil y, además, una combinación **mínima**: pública + SMTP. Cada combinación usa un tipo de llave distinto (`guid`, `int`, `long`).
   - `dotnet new kitweb-entity` cuatro veces: `VerifyParent` (sin opciones), `VerifyItem` (padre + código + activo), `VerifyTag` (solo código) y `VerifyNote` (activo + padre). Aplica las líneas del comentario REGISTRO como lo haría la IA (`DbSet`, enlace del menú y permisos). Estos nombres de prueba solo existen en `.verify/`.
   - `dotnet ef migrations add InitialCreate` (valida el modelo con el proveedor real), `dotnet format --verify-no-changes` y `dotnet build -c Release` (analizadores, warnings como errores) del sitio y los tests.
3. Con `--run-tests`, ejecuta los tests generados: páginas reales por HTTP con su token antiforgery (AngleSharp), cuenta, administración, arquitectura y una clase por entidad (xUnit v3 + Testcontainers + Respawn; requiere Docker).
4. Con `--smoke-sqlserver` / `--smoke-postgresql`, arranca el sitio contra la base real (migración incluida) y comprueba por HTTP: salud, CSP estricta sin scripts inline, trace id, 404 con el layout y, según el perfil, que el listado pide login (y que el login trae token antiforgery) o que es público. Al final borra la base temporal si están `sqlcmd` o `psql` en el PATH.

## Uso
```bash
python scripts/verify/verify-template.py
python scripts/verify/verify-template.py --profiles public --databases postgresql
python scripts/verify/verify-template.py --framework net11.0
python scripts/verify/verify-template.py --run-tests
python scripts/verify/verify-template.py --smoke-sqlserver "Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True"
python scripts/verify/verify-template.py --smoke-postgresql "Host=localhost;Port=5432;Username=postgres;Password=<tu-clave>"
```
Requisitos: SDK de .NET del framework elegido, Python 3 y `dotnet-ef`. Para las pruebas de humo, un servidor del motor (LocalDB en Windows sirve para SQL Server; para PostgreSQL, un contenedor temporal con una clave generada).

La CI (`.github/workflows/kit-checks.yml`) corre la matriz completa con `--run-tests` (los runners de GitHub tienen Docker) en cada push.

## Al cambiar una plantilla
- Las variantes se escriben con condiciones del motor de plantillas: `#if (security)`, `#if (!security)`, `#if (sqlserver)`, `#if (postgresql)`, `#if (smtpEmail)` en C#; `@*#if (...)*@ … @*#endif*@` en Razor (`.cshtml`); `<!--#if (...) -->` en XML y `//#if (...)` en JSON. Archivos completos de un perfil: `sources.modifiers` en `.template.config/template.json`. `wwwroot/lib` es `copyOnly` (no se procesa).
- Correr `verify-template.py` (y `--run-tests` y las pruebas de humo si el cambio afecta comportamiento) y `python scripts/check-kit.py`.
- Si el cambio altera una regla, actualizar el standard que enlaza ese archivo.
