using System.Linq.Expressions;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
#if (security)
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
#endif
using Microsoft.EntityFrameworkCore;
using KitWeb.Domain.Common;
using KitWeb.Infrastructure.Persistence.Converters;
#if (security)
using KitWeb.Infrastructure.Identity;
#endif

namespace KitWeb.Infrastructure.Persistence;

// Con seguridad hereda de IdentityDbContext (tablas AspNet*); sin seguridad, de DbContext.
public class AppDbContext(DbContextOptions<AppDbContext> options)
#if (security)
    : IdentityDbContext<AppUser, AppRole, EntityKey>(options), IDataProtectionKeyContext
#endif
#if (!security)
    : DbContext(options), IDataProtectionKeyContext
#endif
{
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();
#if (security)
    public DbSet<SecurityEvent> SecurityEvents => Set<SecurityEvent>();
#endif

    // Entidades de negocio: un DbSet por entidad (lo indica `dotnet new KIT_ENTITY_TEMPLATE_NAME`). Define el nombre de la tabla.

    // Todas las fechas se guardan y se leen como UTC (Kind = Utc). La vista las convierte con DisplayTime (standards/15).
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);   // primero (con seguridad crea el modelo de Identity)

        // Una clase IEntityTypeConfiguration<T> por entidad (en Features/{Entities}/{Entity}.cs o en Persistence/Configurations).
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Filtro global de soft delete para toda entidad ISoftDelete.
        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            if (!typeof(ISoftDelete).IsAssignableFrom(entityType.ClrType) || entityType.BaseType is not null)
                continue;

            var parameter = Expression.Parameter(entityType.ClrType, "e");
            var body = Expression.Not(Expression.Property(parameter, nameof(ISoftDelete.IsDeleted)));
            builder.Entity(entityType.ClrType).HasQueryFilter(Expression.Lambda(body, parameter));
        }
    }
}
