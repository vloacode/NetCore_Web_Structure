using Microsoft.AspNetCore.Mvc;
using KitWeb.Application.Common.Results;
using KitWeb.Application.Common.Security;
using KitWeb.Application.Features.Auth;
using KitWeb.Web.Authorization;
using KitWeb.Web.Pages;

namespace KitWeb.Pages.Admin.Users;

/// <summary>Acciones de administración (escritura): página aparte con Users.Manage; Details solo pide Users.Read (standards/06).</summary>
[HasPermission(Permissions.Users.Manage)]
public sealed class EditModel(IUserAdminService users) : KitPageModel
{
    public UserDetailDto UserDetail { get; private set; } = null!;
    public IReadOnlyList<string> AvailableRoles { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(EntityKey id, CancellationToken ct) => await LoadAsync(id, ct) ?? Page();

    public Task<IActionResult> OnPostRolesAsync(EntityKey id, List<string> roles, CancellationToken ct)
        => RunAsync(id, users.SetRolesAsync(id, roles, ct), "Roles actualizados.", ct);

    public Task<IActionResult> OnPostActivateAsync(EntityKey id, CancellationToken ct)
        => RunAsync(id, users.SetActiveAsync(id, true, ct), "Usuario activado.", ct);

    public Task<IActionResult> OnPostDeactivateAsync(EntityKey id, CancellationToken ct)
        => RunAsync(id, users.SetActiveAsync(id, false, ct), "Usuario desactivado.", ct);

    public Task<IActionResult> OnPostLockAsync(EntityKey id, CancellationToken ct)
        => RunAsync(id, users.LockAsync(id, null, ct), "Usuario bloqueado.", ct);

    public Task<IActionResult> OnPostUnlockAsync(EntityKey id, CancellationToken ct)
        => RunAsync(id, users.UnlockAsync(id, ct), "Usuario desbloqueado.", ct);

    public Task<IActionResult> OnPostSendResetAsync(EntityKey id, CancellationToken ct)
        => RunAsync(id, users.SendPasswordResetAsync(id, ct), "Enlace enviado.", ct);

    public Task<IActionResult> OnPostRevokeSessionsAsync(EntityKey id, CancellationToken ct)
        => RunAsync(id, users.RevokeSessionsAsync(id, ct), "Sesiones cerradas.", ct);

    private async Task<IActionResult> RunAsync(EntityKey id, Task<Result> action, string message, CancellationToken ct)
    {
        var result = await action;
        if (result.IsSuccess)
            return RedirectWithMessage("./Edit", message, new { id });

        if (await LoadAsync(id, ct) is { } notFound) return notFound;
        return PageWithError(result.Error);
    }

    private async Task<IActionResult?> LoadAsync(EntityKey id, CancellationToken ct)
    {
        var result = await users.GetByIdAsync(id, ct);
        if (result.IsFailure) return PageWithError(result.Error);
        UserDetail = result.Value;
        AvailableRoles = await users.GetRoleNamesAsync(ct);
        return null;
    }
}
