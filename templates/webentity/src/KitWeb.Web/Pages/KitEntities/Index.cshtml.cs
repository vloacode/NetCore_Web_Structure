using Microsoft.AspNetCore.Mvc;
using KitWeb.Application.Common.Paging;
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
public sealed class IndexModel(IKitEntityService service) : KitPageModel
{
    [BindProperty(SupportsGet = true)] public KitEntityFilter Filter { get; set; } = new();
    public PagedResult<KitEntityDto> Items { get; private set; } = new([], 1, 20, 0);

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var result = await service.GetPagedAsync(Filter, ct);
        if (result.IsFailure) return PageWithError(result.Error);
        Items = result.Value;
        return Page();
    }
}
