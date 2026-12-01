using System.Linq.Expressions;
using FluentValidation;
using KitWeb.Application.Common.Paging;
using KitWeb.Application.Common.Results;

namespace KitWeb.Features.KitEntities;

// ---------- DTOs y formularios (las páginas los enlazan con [BindProperty]: propiedades { get; set; }) ----------

public sealed record KitEntityDto(
    EntityKey Id,
    string Name,
#if (code)
    string Code,
#endif
#if (active)
    bool IsActive,
#endif
#if (hasParent)
    EntityKey KitParentId,
    string KitParentName,
#endif
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    string RowVersion);      // token de concurrencia: viaja en un campo oculto del formulario de edición

public sealed class CreateKitEntityRequest
{
    public string Name { get; set; } = string.Empty;
#if (code)
    public string Code { get; set; } = string.Empty;
#endif
#if (hasParent)
    public EntityKey KitParentId { get; set; }
#endif
}

public sealed class UpdateKitEntityRequest
{
    public string Name { get; set; } = string.Empty;
#if (active)
    public bool IsActive { get; set; }
#endif
#if (hasParent)
    public EntityKey KitParentId { get; set; }
#endif
    public string RowVersion { get; set; } = string.Empty;
}

/// <summary>Filtros + paginación (formulario GET del listado: la URL se puede compartir).</summary>
public sealed class KitEntityFilter : PaginationParams
{
    public string? Search { get; set; }
#if (hasParent)
    public EntityKey? KitParentId { get; set; }
#endif
#if (active)
    public bool? IsActive { get; set; }
#endif
    public string? SortBy { get; set; }          // valores permitidos: los del switch de la spec
    public bool SortDescending { get; set; }
}

// ---------- Errores (nunca strings sueltos en el service) ----------

public static class KitEntityErrors
{
    public static Error NotFound(EntityKey id) => Error.NotFound("KitEntity.NotFound", $"No existe el registro {id}.");
#if (code)
    public static Error CodeAlreadyExists(string code) => Error.Conflict("KitEntity.CodeAlreadyExists", $"Ya existe un registro con código '{code}'.");
#endif
#if (hasParent)
    public static Error KitParentNotFound(EntityKey id) => Error.Validation("KitEntity.KitParentNotFound", $"El KitParent {id} no existe.");
#endif
    public static readonly Error ConcurrencyConflict =
        Error.Conflict("KitEntity.Concurrency", "El registro fue modificado por otro usuario. Recargue e intente de nuevo.");
}

// ---------- Mapeo manual (sin AutoMapper) ----------

public static class KitEntityMappings
{
    /// <summary>Proyección traducible a SQL: usar con ListAsync / PagedListAsync / FirstOrDefaultAsync(spec, Projection).</summary>
    public static readonly Expression<Func<KitEntity, KitEntityDto>> Projection = e => new KitEntityDto(
        e.Id,
        e.Name,
#if (code)
        e.Code,
#endif
#if (active)
        e.IsActive,
#endif
#if (hasParent)
        e.KitParentId,
        e.KitParent.Name,
#endif
        e.CreatedAt,
        e.UpdatedAt,
        e.RowVersion.ToString());

    public static KitEntity ToEntity(this CreateKitEntityRequest request) => new()
    {
        Name = request.Name.Trim(),
#if (code)
        Code = request.Code.Trim().ToUpperInvariant(),
#endif
#if (hasParent)
        KitParentId = request.KitParentId,
#endif
    };

    /// <summary>Formulario de edición precargado con lo que hay en la BD (incluida la RowVersion leída).</summary>
    public static UpdateKitEntityRequest ToUpdateRequest(this KitEntityDto dto) => new()
    {
        Name = dto.Name,
#if (active)
        IsActive = dto.IsActive,
#endif
#if (hasParent)
        KitParentId = dto.KitParentId,
#endif
        RowVersion = dto.RowVersion,
    };

    public static void ApplyTo(this UpdateKitEntityRequest request, KitEntity entity)
    {
        entity.Name = request.Name.Trim();
#if (active)
        entity.IsActive = request.IsActive;
#endif
#if (hasParent)
        entity.KitParentId = request.KitParentId;
#endif
    }
}

// ---------- Validadores: forma de la entrada (las reglas que necesitan BD van en el service) ----------

public sealed class CreateKitEntityRequestValidator : AbstractValidator<CreateKitEntityRequest>
{
    public CreateKitEntityRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200).WithName("Nombre");
#if (code)
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50).WithName("Código");
#endif
#if (hasParent)
        RuleFor(x => x.KitParentId).NotEmpty().WithName("KitParent");
#endif
    }
}

public sealed class UpdateKitEntityRequestValidator : AbstractValidator<UpdateKitEntityRequest>
{
    public UpdateKitEntityRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200).WithName("Nombre");
#if (hasParent)
        RuleFor(x => x.KitParentId).NotEmpty().WithName("KitParent");
#endif
        RuleFor(x => x.RowVersion).NotEmpty().Must(v => Guid.TryParse(v, out _)).WithMessage("Token de concurrencia inválido.");
    }
}
