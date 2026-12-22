using System.Collections.Concurrent;
using System.Data.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
#if (sqlserver)
using Microsoft.Data.SqlClient;
#endif
using Microsoft.Extensions.DependencyInjection;
#if (postgresql)
using Npgsql;
#endif
using Respawn;
#if (sqlserver)
using Testcontainers.MsSql;
#endif
#if (postgresql)
using Testcontainers.PostgreSql;
#endif
using KitWeb.Application.Abstractions.Services;
using KitWeb.Infrastructure.Persistence;

namespace KitWeb.IntegrationTests;

/// <summary>Un contenedor del motor del perfil para toda la colección de tests. La BD se limpia con Respawn entre tests.</summary>
public sealed class WebFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Imagen fija y explícita: misma versión mayor que producción (standards/13).
#if (sqlserver)
    private readonly MsSqlContainer _db = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
#endif
#if (postgresql)
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:17").Build();
#endif
    private Respawner? _respawner;

    public string ConnectionString => _db.GetConnectionString();

    /// <summary>Emails "enviados" durante los tests (confirmación, recuperación…): los tests leen los enlaces de aquí.</summary>
    public CapturingEmailSender Emails { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", ConnectionString);
        builder.UseSetting("Database:ApplyMigrationsOnStartup", "true");
        // Todos los tests llegan desde la misma IP: sin esto, el rate limiting los cortaría con 429.
        builder.UseSetting("RateLimiting:GlobalPermitLimit", "100000");
#if (security)
        builder.UseSetting("RateLimiting:AccountPermitLimit", "100000");
        builder.UseSetting("Security:RequireAdminTwoFactor", "false");   // el admin sembrado no tiene 2FA; se prueba en SecurityHardeningTests
        builder.UseSetting("App:BaseUrl", "https://localhost");
        builder.UseSetting("Seed:AdminEmail", TestUsers.AdminEmail);
        builder.UseSetting("Seed:AdminPassword", TestUsers.AdminPassword);
#endif
#if (smtpEmail)
        // SMTP válido para pasar la validación de opciones; los emails los atrapa CapturingEmailSender.
        builder.UseSetting("Smtp:Host", "localhost");
        builder.UseSetting("Smtp:FromAddress", "tests@kitweb.local");
#endif
        builder.ConfigureTestServices(services => services.AddSingleton<IEmailSender>(Emails));
    }

    /// <summary>
    /// Cliente que habla HTTPS (las cookies de sesión y antiforgery son Secure) y no sigue redirecciones:
    /// los tests comprueban a dónde redirige cada formulario (patrón PRG).
    /// </summary>
    public HttpClient CreateBrowser()
        => CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });

    public async ValueTask InitializeAsync()
    {
        await _db.StartAsync();
        _ = Server;   // fuerza el arranque: migraciones + seed

        await using var connection = await OpenConnectionAsync();
        _respawner = await CreateRespawnerAsync(connection);
    }

    private static async Task<Respawner?> CreateRespawnerAsync(DbConnection connection)
    {
        try
        {
            return await Respawner.CreateAsync(connection, new RespawnerOptions
            {
#if (sqlserver)
                DbAdapter = DbAdapter.SqlServer,
#endif
#if (postgresql)
                DbAdapter = DbAdapter.Postgres,
                SchemasToInclude = ["public"],
#endif
                // No se borran: historial de migraciones, llaves de Data Protection y catálogos sembrados (roles y permisos).
#if (security)
                TablesToIgnore = ["__EFMigrationsHistory", "DataProtectionKeys", "AspNetRoles", "AspNetRoleClaims"]
#else
                TablesToIgnore = ["__EFMigrationsHistory", "DataProtectionKeys"]
#endif
            });
        }
        catch (InvalidOperationException)
        {
            return null;   // proyecto recién creado: todavía no hay tablas que limpiar
        }
    }

    /// <summary>Deja la BD como recién creada antes de cada test.</summary>
    public async Task ResetDatabaseAsync()
    {
        Emails.Clear();
        if (_respawner is not null)
        {
            await using var connection = await OpenConnectionAsync();
            await _respawner.ResetAsync(connection);
        }
#if (security)
        await DatabaseSeeder.SeedAsync(Services);   // recrea el admin (AspNetUsers se vació)
#endif
    }

    /// <summary>Inserta datos de prueba con el DbContext real (interceptor de auditoría incluido).</summary>
    public async Task<TEntity> SeedAsync<TEntity>(TEntity entity) where TEntity : class
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Add(entity);
        await db.SaveChangesAsync();
        return entity;
    }

    /// <summary>Consulta la BD directamente para verificar el efecto de un formulario.</summary>
    public async Task<T> QueryAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        await using var scope = Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public override async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
        await base.DisposeAsync();
    }

    private async Task<DbConnection> OpenConnectionAsync()
    {
#if (sqlserver)
        DbConnection connection = new SqlConnection(ConnectionString);
#endif
#if (postgresql)
        DbConnection connection = new NpgsqlConnection(ConnectionString);
#endif
        await connection.OpenAsync();
        return connection;
    }
}

/// <summary>Emisor de email de los tests: guarda los mensajes en memoria.</summary>
public sealed class CapturingEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<SentEmail> _sent = new();

    public IReadOnlyList<SentEmail> Sent => [.. _sent];

    public Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default)
    {
        _sent.Enqueue(new SentEmail(to, subject, System.Net.WebUtility.HtmlDecode(htmlBody)));
        return Task.CompletedTask;
    }

    public void Clear() => _sent.Clear();
}

public sealed record SentEmail(string To, string Subject, string Body)
{
    /// <summary>Primer enlace del cuerpo, relativo al sitio (para pedirlo con el cliente de pruebas).</summary>
    public string Link
    {
        get
        {
            var start = Body.IndexOf("https://localhost", StringComparison.Ordinal);
            if (start < 0) throw new InvalidOperationException("El email no tiene enlace: " + Body);
            var end = Body.IndexOfAny([' ', '\n'], start);
            return Body[(start + "https://localhost".Length)..(end < 0 ? Body.Length : end)];
        }
    }
}

[CollectionDefinition(nameof(WebCollection))]
public sealed class WebCollection : ICollectionFixture<WebFactory>;
