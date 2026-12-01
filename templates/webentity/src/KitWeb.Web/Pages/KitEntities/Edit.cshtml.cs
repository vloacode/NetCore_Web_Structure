using FluentValidation;
using Microsoft.AspNetCore.Mvc;
#if (hasParent)
using Microsoft.AspNetCore.Mvc.Rendering;
using KitWeb.Domain.Common;
using KitWeb.Features.ParentFeature;
#endif
#if (security)
using KitWeb.Application.Common.Security;
using KitWeb.Web.Authorization;
#endif
using KitWeb.Features.KitEntities;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.KitEntities;

#if (security)
[HasPermission(Permissions.KitEntities.Write)]
#endif
#if (hasParent)
public sealed class EditModel(IKitEntityService service, IKitParentService kitParents, IValidator<UpdateKitEntityRequest> validator) : KitPageModel
#else
public sealed class EditModel(IKitEntityService service, IValidator<UpdateKitEntityRequest> validator) : KitPageModel
#endif
{
    [BindProperty] public UpdateKitEntityRequest Input { get; set; } = new();
    public EntityKey Id { get; private set; }
#if (code)
    public string Code { get; private set; } = string.Empty;
#endif
#if (hasParent)
    public IEnumerable<SelectListItem> KitParentOptions { get; private set; } = [];
#endif

    public async Task<IActionResult> OnGetAsync(EntityKey id, CancellationToken ct)
    {
        var result = await service.GetByIdAsync(id, ct);
        if (result.IsFailure) return PageWithError(result.Error);

        Id = id;
#if (code)
        Code = result.Value.Code;
#endif
        Input = result.Value.ToUpdateRequest();
#if (hasParent)
        await LoadOptionsAsync(ct);
#endif
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(EntityKey id, CancellationToken ct)
    {
        Id = id;
#if (code)
        var current = await service.GetByIdAsync(id, ct);
        if (current.IsFailure) return PageWithError(current.Error);
        Code = current.Value.Code;
#endif
#if (hasParent)
        await LoadOptionsAsync(ct);
#endif
        if (!await ValidateAsync(validator, Input, ct))
            return Page();

        var result = await service.UpdateAsync(id, Input, ct);
        return result.IsSuccess
            ? RedirectWithMessage("./Details", "Cambios guardados.", new { id })
            : PageWithError(result.Error);
    }
#if (hasParent)

    private async Task LoadOptionsAsync(CancellationToken ct)
    {
        var options = await kitParents.GetOptionsAsync(ct);
        KitParentOptions = options.IsSuccess
            ? options.Value.Select(o => new SelectListItem(o.Text, o.Id.ToInvariantString()))
            : [];
    }
#endif
}
