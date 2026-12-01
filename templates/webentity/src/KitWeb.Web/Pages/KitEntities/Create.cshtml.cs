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
public sealed class CreateModel(IKitEntityService service, IKitParentService kitParents, IValidator<CreateKitEntityRequest> validator) : KitPageModel
#else
public sealed class CreateModel(IKitEntityService service, IValidator<CreateKitEntityRequest> validator) : KitPageModel
#endif
{
    [BindProperty] public CreateKitEntityRequest Input { get; set; } = new();
#if (hasParent)
    public IEnumerable<SelectListItem> KitParentOptions { get; private set; } = [];
#endif

#if (hasParent)
    public async Task OnGetAsync(CancellationToken ct) => await LoadOptionsAsync(ct);
#else
    public void OnGet()
    {
    }
#endif

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
#if (hasParent)
        await LoadOptionsAsync(ct);
#endif
        if (!await ValidateAsync(validator, Input, ct))
            return Page();

        var result = await service.CreateAsync(Input, ct);
        return result.IsSuccess
            ? RedirectWithMessage("./Details", "Registro creado.", new { id = result.Value.Id })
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
