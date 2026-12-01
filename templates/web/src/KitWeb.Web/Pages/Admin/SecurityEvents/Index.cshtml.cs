using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using KitWeb.Application.Common.Paging;
using KitWeb.Application.Common.Security;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Authorization;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Admin.SecurityEvents;

[HasPermission(Permissions.Audit.Read)]
public sealed class IndexModel(ISecurityEventService events) : KitPageModel
{
    private static readonly IReadOnlyList<string> _types = typeof(SecurityEventTypes)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.IsLiteral)
        .Select(f => (string)f.GetRawConstantValue()!)
        .Order(StringComparer.Ordinal)
        .ToList();

    [BindProperty(SupportsGet = true)] public SecurityEventFilter Filter { get; set; } = new();
    public PagedResult<SecurityEventDto> Events { get; private set; } = new([], 1, 20, 0);
    public IEnumerable<SelectListItem> TypeOptions => _types.Select(t => new SelectListItem(t, t));

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var result = await events.GetPagedAsync(Filter, ct);
        if (result.IsFailure) return PageWithError(result.Error);
        Events = result.Value;
        return Page();
    }
}
