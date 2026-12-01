using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using KitWeb.Domain.Common;
#if (hasParent)
using KitWeb.Features.ParentFeature;
#endif
#if (code)
using KitWeb.Infrastructure.Persistence;
#endif
using KitWeb.Infrastructure.Persistence.Configurations;

namespace KitWeb.Features.KitEntities;

// REGISTRO (copiar una vez y borrar este comentario):
//   Infrastructure/Persistence/AppDbContext.cs  ->  using KitWeb.Features.KitEntities;  +  public DbSet<KitEntity> KitEntities => Set<KitEntity>();
#if (security)
//   Application/Common/Security/Permissions.cs  ->  public static class KitEntities { public const string Read = "kitentities.read"; public const string Write = "kitentities.write"; public const string Delete = "kitentities.delete"; }
#endif
//   Pages/Shared/_Layout.cshtml  ->  <li class="nav-item"><a class="nav-link" asp-page="/KitEntities/Index">KitEntities</a></li>
//   Después: dotnet format, dotnet build y dotnet ef migrations add AddKitEntity -p src/KitWeb.Web -o Infrastructure/Persistence/Migrations

public class KitEntity : BaseEntity
{
    // Name es representativo: renombrarlo y agregar las propiedades reales del dominio (docs/05-domain-model.md).
    public string Name { get; set; } = string.Empty;
#if (code)
    public string Code { get; set; } = string.Empty;      // identificador de negocio único (renombrarlo: Isbn, Sku, TaxId…)
#endif
#if (active)
    public bool IsActive { get; set; } = true;            // bool que arranca en true: inicializador C#, no HasDefaultValue
#endif
#if (hasParent)

    public EntityKey KitParentId { get; set; }
    public KitParent KitParent { get; set; } = null!;
#endif
}

public sealed class KitEntityConfiguration : BaseEntityConfiguration<KitEntity>
{
    public override void Configure(EntityTypeBuilder<KitEntity> builder)
    {
        base.Configure(builder);
        // Sin ToTable: el nombre sale del DbSet (KitEntities) y en PostgreSQL se convierte a snake_case.

        builder.Property(e => e.Name).HasMaxLength(200).IsRequired();
        // Decimales siempre con precisión: builder.Property(e => e.Amount).HasPrecision(18, 2);
#if (code)
        builder.Property(e => e.Code).HasMaxLength(50).IsRequired();

        // Único solo entre los no eliminados (soft delete).
        builder.HasIndex(e => e.Code).IsUnique().HasFilter(SqlDialect.NotDeleted);
#endif
#if (hasParent)

        builder.HasOne(e => e.KitParent)
               .WithMany()
               .HasForeignKey(e => e.KitParentId)
               .OnDelete(DeleteBehavior.Restrict);   // con soft delete, nunca Cascade en negocio
#endif
    }
}
