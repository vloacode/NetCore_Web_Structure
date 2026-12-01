using Microsoft.AspNetCore.Mvc;
#if (security)
using KitWeb.Application.Common.Security;
using KitWeb.Web.Authorization;
#endif
using KitWeb.Features.KitEntities;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.KitEntities;

#if (security)
[HasPermission(Permissions.KitEntities.Read)]
#endif
public sealed class DetailsModel(IKitEntityService service) : KitPageModel
{
    public KitEntityDto Item { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(EntityKey id, CancellationToken ct)
    {
        var result = await service.GetByIdAsync(id, ct);
        if (result.IsFailure) return PageWithError(result.Error);
        Item = result.Value;
        return Page();
    }
}
