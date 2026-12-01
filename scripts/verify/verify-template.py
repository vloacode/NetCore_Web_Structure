"""Verifica las plantillas `dotnet new` del kit (templates/web y templates/webentity) en la matriz perfil × motor.

Uso:
  python scripts/verify/verify-template.py
      Genera las combinaciones (secure/public × sqlserver/postgresql) y una mínima (pública + email SMTP).
      En cada una: kitweb-entity (4 entidades: sin opciones, padre + código + activo, solo código, activo + padre),
      registro (DbSet, menú, permisos), migración InitialCreate, dotnet format --verify-no-changes y build Release
      (analizadores, warnings como errores). Cada combo usa un tipo de llave primaria distinto (guid / int / long)
      para cubrir los tres; --key fuerza uno.
  python scripts/verify/verify-template.py --profiles public --databases postgresql
  python scripts/verify/verify-template.py --framework net11.0
  python scripts/verify/verify-template.py --run-tests
      Además ejecuta los tests generados (páginas reales con Testcontainers + AngleSharp; requiere Docker).
  python scripts/verify/verify-template.py --smoke-sqlserver "Server=(localdb)\\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True"
  python scripts/verify/verify-template.py --smoke-postgresql "Host=localhost;Port=5432;Username=postgres;Password=<clave>"
      Además: arranque contra la BD real y pruebas de humo por HTTP (salud, CSP, login, permisos). La BD temporal se borra al final.

Las plantillas se instalan en un "hive" propio dentro de .verify/ (no toca las plantillas instaladas del usuario).
Requisitos: SDK de .NET del framework elegido, Python 3 y dotnet-ef. Código de salida 1 si algo falla.
"""
import argparse
import os
import pathlib
import re
import shutil
import subprocess
import sys
import time
import urllib.error
import urllib.request

for _stream in (sys.stdout, sys.stderr):
    if hasattr(_stream, "reconfigure"):
        _stream.reconfigure(encoding="utf-8")

HERE = pathlib.Path(__file__).resolve().parent
KIT = HERE.parents[1]
WORK = KIT / ".verify"
HIVE = WORK / "hive"
APP = "KitVerify"
PORTS = {("secure", "sqlserver"): 5299, ("public", "sqlserver"): 5298,
         ("secure", "postgresql"): 5297, ("public", "postgresql"): 5296}
ENTITIES = [
    # (nombre, plural, opciones)
    ("VerifyParent", "VerifyParents", []),
    ("VerifyItem", "VerifyItems", ["--parent", "VerifyParent", "--code", "true", "--active", "true"]),
    ("VerifyTag", "VerifyTags", ["--code", "true"]),
    ("VerifyNote", "VerifyNotes", ["--active", "true", "--parent", "VerifyParent"]),
]


def run(cmd, cwd, check=True, env=None):
    env = dict(env or os.environ, PYTHONIOENCODING="utf-8", DOTNET_CLI_TELEMETRY_OPTOUT="1")
    result = subprocess.run(cmd, cwd=cwd, capture_output=True, text=True, encoding="utf-8", errors="replace", env=env)
    if check and result.returncode != 0:
        tail = "\n".join((result.stdout + result.stderr).splitlines()[-30:])
        raise RuntimeError(f"Falló: {' '.join(cmd)}\n{tail}")
    return result


def dotnet_new(args, cwd):
    return run(["dotnet", "new", *args, "--debug:custom-hive", str(HIVE)], cwd)


def install_templates():
    if HIVE.exists():
        shutil.rmtree(HIVE)
    for template in ("web", "webentity"):
        dotnet_new(["install", str(KIT / "templates" / template)], KIT)


def register_entity(root: pathlib.Path, entity_file: pathlib.Path):
    """Aplica las líneas del comentario REGISTRO, igual que lo haría la IA o el desarrollador."""
    web = root / "src" / f"{APP}.Web"
    text = entity_file.read_text(encoding="utf-8")

    dbset = re.search(r"AppDbContext\.cs\s+->\s+(using [^;]+;)\s+\+\s+(public DbSet<[^;]+;)", text)
    context = web / "Infrastructure/Persistence/AppDbContext.cs"
    source = context.read_text(encoding="utf-8")
    source = source.replace("namespace ", f"{dbset.group(1)}\n\nnamespace ", 1)
    source = re.sub(r"(    // Entidades de negocio:[^\n]*\n)", lambda m: m.group(1) + f"    {dbset.group(2)}\n", source, count=1)
    context.write_text(source, encoding="utf-8")

    menu = re.search(r"_Layout\.cshtml\s+->\s+(<li .+</li>)\s*$", text, re.M)
    layout = web / "Pages/Shared/_Layout.cshtml"
    source = layout.read_text(encoding="utf-8")
    source = source.replace("                    </ul>\n", f"                        {menu.group(1)}\n                    </ul>\n", 1)
    layout.write_text(source, encoding="utf-8")

    permissions = re.search(r"Permissions\.cs\s+->\s+(public static class .+\})\s*$", text, re.M)
    if permissions:
        path = web / "Application/Common/Security/Permissions.cs"
        source = path.read_text(encoding="utf-8")
        source = source.replace("    /// <summary>Todos los permisos", f"    {permissions.group(1)}\n\n    /// <summary>Todos los permisos", 1)
        path.write_text(source, encoding="utf-8")


def build(name, profile, database, framework, email="log", key="guid"):
    folder = WORK / name
    if folder.exists():
        shutil.rmtree(folder)
    folder.mkdir(parents=True)
    secure = str(profile == "secure").lower()
    options = ["--security", secure, "--database", database, "--email", email, "--framework", framework, "--key", key]
    dotnet_new(["kitweb", "-n", APP, "-o", APP, *options], folder)
    root = folder / APP
    web = root / "src" / f"{APP}.Web"
    for entity, plural, extra in ENTITIES:
        dotnet_new(["kitweb-entity", "-n", entity, *extra, "--app", APP, "--security", secure, "--database", database], root)
        register_entity(root, web / "Features" / plural / f"{entity}.cs")
    run(["dotnet", "build", "-nologo"], root)
    run(["dotnet", "ef", "migrations", "add", "InitialCreate", "-o", "Infrastructure/Persistence/Migrations",
         "--project", str(web)], root)
    run(["dotnet", "format", str(root / f"{APP}.slnx")], root, check=False)
    run(["dotnet", "format", str(root / f"{APP}.slnx"), "--verify-no-changes"], root)
    run(["dotnet", "build", "-c", "Release", "-nologo"], root)
    print(f"  generado (llave {key}, email {email}) + kitweb-entity ×{len(ENTITIES)} + migración + format + build Release: OK")
    return root


def run_tests(root: pathlib.Path):
    result = run(["dotnet", "test", "-c", "Release", "--no-build"], root, check=False)
    summary = [l.strip() for l in result.stdout.splitlines() if re.search(r"total:|succeeded:|failed:", l)]
    print("  tests de páginas (Testcontainers + AngleSharp): " + " ".join(summary))
    if result.returncode != 0:
        tail = "\n".join((result.stdout + result.stderr).splitlines()[-40:])
        raise RuntimeError(f"tests con fallas\n{tail}")


def base_to_psql_uri(base: str, dbname: str) -> str:
    parts = {k.lower(): v for k, v in (p.split("=", 1) for p in base.split(";") if "=" in p)}
    return (f"postgresql://{parts.get('username', 'postgres')}:{parts.get('password', '')}@"
            f"{parts.get('host', 'localhost')}:{parts.get('port', '5432')}/{dbname}")


def drop_database(database: str, base: str, name: str, cwd: pathlib.Path):
    if database == "sqlserver" and shutil.which("sqlcmd"):
        server = re.search(r"Server=([^;]+)", base, re.I).group(1)
        run(["sqlcmd", "-S", server, "-Q",
             f"ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}];"], cwd, check=False)
    elif database == "postgresql" and shutil.which("psql"):
        run(["psql", base_to_psql_uri(base, "postgres"), "-c", f'DROP DATABASE IF EXISTS "{name}" WITH (FORCE);'], cwd, check=False)
    else:
        print(f"  (borra a mano la base temporal '{name}' si ya no la necesitas)")


class _NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *args, **kwargs):
        return None


def http_get(url: str):
    """GET sin seguir redirecciones: devuelve (status, headers, cuerpo)."""
    opener = urllib.request.build_opener(_NoRedirect)
    try:
        with opener.open(url, timeout=10) as response:
            return response.status, response.headers, response.read().decode("utf-8", "replace")
    except urllib.error.HTTPError as error:
        return error.code, error.headers, error.read().decode("utf-8", "replace")


def smoke_checks(port: int, profile: str) -> list[str]:
    base = f"http://localhost:{port}"
    failures = []

    def check(label, condition):
        print(f"    {'OK ' if condition else 'FALLA'} {label}")
        if not condition:
            failures.append(label)

    status, headers, body = http_get(f"{base}/")
    check("inicio 200", status == 200)
    check("CSP estricta sin unsafe-inline", "script-src 'self'" in (headers.get("Content-Security-Policy") or "")
          and "unsafe-inline" not in (headers.get("Content-Security-Policy") or ""))
    check("X-Trace-Id presente", bool(headers.get("X-Trace-Id")))
    check("sin scripts inline en el HTML", re.search(r"<script(?![^>]*\bsrc=)[^>]*>", body) is None)
    status, _, body = http_get(f"{base}/no-existe")
    check("404 con la página del sitio", status == 404 and "Página no encontrada" in body)
    status, headers, _ = http_get(f"{base}/VerifyParents")
    if profile == "secure":
        check("listado sin sesión → login", status == 302 and "/Account/Login" in (headers.get("Location") or ""))
        status, _, body = http_get(f"{base}/Account/Login")
        check("login 200 con token antiforgery", status == 200 and "__RequestVerificationToken" in body)
    else:
        check("listado público 200", status == 200)
        status, _, body = http_get(f"{base}/VerifyParents/Create")
        check("formulario de alta 200 con token antiforgery", status == 200 and "__RequestVerificationToken" in body)
    return failures


def smoke(profile: str, database: str, root: pathlib.Path, base: str):
    web = root / "src" / f"{APP}.Web"
    name = f"kitverify_{profile}_{int(time.time())}"
    port = PORTS[(profile, database)]
    env = dict(os.environ, ASPNETCORE_ENVIRONMENT="Development", ConnectionStrings__Default=f"{base.rstrip(';')};Database={name}",
               Database__ApplyMigrationsOnStartup="true", Cookies__AllowHttp="true")   # pruebas por HTTP sin certificado
    if profile == "secure":
        env.update(Seed__AdminEmail="admin@verify.local", Seed__AdminPassword="Admin#Pass12345",
                   App__BaseUrl=f"http://localhost:{port}", App__AppName="KitVerify")
    log = root / "run.log"
    with log.open("w", encoding="utf-8") as handle:
        process = subprocess.Popen(["dotnet", "run", "--no-build", "-c", "Release", "--no-launch-profile",
                                    "--urls", f"http://localhost:{port}"], cwd=web, env=env, stdout=handle, stderr=subprocess.STDOUT)
    try:
        for _ in range(120):
            try:
                urllib.request.urlopen(f"http://localhost:{port}/health/ready", timeout=2)
                break
            except OSError:
                if process.poll() is not None:
                    raise RuntimeError(f"El sitio terminó al arrancar. Ver {log}")
                time.sleep(1)
        else:
            raise RuntimeError(f"El sitio no respondió /health/ready. Ver {log}")
        failures = smoke_checks(port, profile)
        if failures:
            raise RuntimeError("pruebas de humo con fallas: " + ", ".join(failures))
    finally:
        process.terminate()
        try:
            process.wait(timeout=15)
        except subprocess.TimeoutExpired:
            process.kill()
        drop_database(database, base, name, root)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--profiles", default="secure,public")
    parser.add_argument("--databases", default="sqlserver,postgresql")
    parser.add_argument("--framework", default="net10.0")
    parser.add_argument("--no-minimal", action="store_true", help="omite la combinación mínima (pública + SMTP)")
    parser.add_argument("--smoke-sqlserver", metavar="CONEXION_SIN_DATABASE")
    parser.add_argument("--smoke-postgresql", metavar="CONEXION_SIN_DATABASE")
    parser.add_argument("--key", choices=["guid", "int", "long"], help="fuerza un tipo de llave en todos los combos")
    parser.add_argument("--run-tests", action="store_true", help="ejecuta los tests con Testcontainers (requiere Docker)")
    args = parser.parse_args()
    smoke_bases = {"sqlserver": args.smoke_sqlserver, "postgresql": args.smoke_postgresql}

    WORK.mkdir(exist_ok=True)
    install_templates()
    databases = [d.strip() for d in args.databases.split(",") if d.strip()]
    profiles = [p.strip() for p in args.profiles.split(",") if p.strip()]
    combos = [(f"{p}-{d}", p, d) for d in databases for p in profiles]
    if not args.no_minimal:
        combos.append(("minimal-public-smtp", "public", databases[-1]))

    # Cada tipo de llave primaria pasa por Identity (perfil secure) y por entidades con FK en algún combo.
    keys = {"secure-sqlserver": "long", "secure-postgresql": "guid", "public-sqlserver": "int",
            "public-postgresql": "guid", "minimal-public-smtp": "int"}
    smtp = {"secure-sqlserver", "minimal-public-smtp"}

    failures = []
    for name, profile, database in combos:
        key = args.key or keys.get(name, "guid")
        label = f"{name} / {key} / {args.framework}"
        print(f"== {label}")
        try:
            root = build(name, profile, database, args.framework, email="smtp" if name in smtp else "log", key=key)
            if args.run_tests:
                run_tests(root)
            base = smoke_bases.get(database)
            if base and not name.startswith("minimal"):
                smoke(profile, database, root, base)
        except RuntimeError as error:
            failures.append(label)
            print(f"  ERROR: {error}")
    print("\nResultado:", "OK" if not failures else "fallas en " + "; ".join(failures))
    sys.exit(1 if failures else 0)


if __name__ == "__main__":
    main()
