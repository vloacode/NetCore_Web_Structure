using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using KitWeb.Application.Abstractions.Persistence;
using KitWeb.Application.Abstractions.Services;
using KitWeb.Infrastructure.Email;
using KitWeb.Infrastructure.Persistence;
using KitWeb.Infrastructure.Persistence.Interceptors;
#if (!security)
using KitWeb.Infrastructure.Services;
#endif

namespace KitWeb.Extensions;

public static class PersistenceExtensions
{
    /// <summary>EF Core + Unit of Work, auditoría, llaves de Data Protection, health check de la BD y servicios de infraestructura.</summary>
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddHttpContextAccessor();

        services.AddScoped<AuditableEntityInterceptor>();
        services.AddDbContext<AppDbContext>((sp, options) => options
#if (sqlserver)
            .UseSqlServer(configuration.GetConnectionString("Default"), sql => sql.EnableRetryOnFailure())
#endif
#if (postgresql)
            .UseNpgsql(configuration.GetConnectionString("Default"), npgsql => npgsql.EnableRetryOnFailure())
            .UseSnakeCaseNamingConvention()
#endif
            .AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>()));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Llaves de Data Protection en la BD (standards/09): cookies de sesión, antiforgery y enlaces de email siguen
        // siendo válidos al reiniciar el contenedor y entre varias instancias. Sin esto, cada reinicio desloguea a todos.
        services.AddDataProtection().PersistKeysToDbContext<AppDbContext>().SetApplicationName("KitWeb");

        // /health/ready verifica la base de datos (standards/10).
        services.AddHealthChecks().AddDbContextCheck<AppDbContext>(tags: ["ready"]);

#if (smtpEmail)
        // Email real por SMTP (MailKit). Desarrollo: Mailpit en docker-compose (http://localhost:8025).
        services.AddOptions<SmtpOptions>().BindConfiguration(SmtpOptions.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
#else
        // Email de desarrollo: se escribe en el log. Para emails reales, generar con --email smtp (standards/09).
        services.AddScoped<IEmailSender, LoggingEmailSender>();
#endif

#if (!security)
        // Sin seguridad no hay usuario autenticado: la auditoría guarda solo fechas.
        services.AddScoped<ICurrentUserService, SystemCurrentUserService>();

#endif
        return services;
    }
}
