using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using KitWeb.Application.Abstractions.Persistence;
using KitWeb.Application.Common.Results;
using KitWeb.Application.Common.Security;
using KitWeb.Application.Features.Auth;
using KitWeb.Domain.Common;
using KitWeb.Infrastructure.Persistence;

namespace KitWeb.Infrastructure.Identity;

public sealed class RoleService(RoleManager<AppRole> roleManager, AppDbContext db, IUnitOfWork uow, ISecurityAuditLog audit) : IRoleService
{
    public async Task<Result<IReadOnlyList<RoleDto>>> GetAllAsync(CancellationToken ct)
    {
        var rows = await db.Roles.AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => new { r.Id, r.Name, r.Description, UserCount = db.UserRoles.Count(ur => ur.RoleId == r.Id) })
            .ToListAsync(ct);

        IReadOnlyList<RoleDto> result = rows
            .Select(r => new RoleDto(r.Id, r.Name!, r.Description, r.UserCount, IsSystem(r.Name)))
            .ToList();
        return Result.Success(result);
    }

    public async Task<Result<RoleDetailDto>> GetByIdAsync(EntityKey id, CancellationToken ct)
    {
        var role = await roleManager.FindByIdAsync(id.ToInvariantString());
        return role is null ? RoleErrors.NotFound(id) : await ToDetailAsync(role);
    }

    public async Task<Result<EntityKey>> CreateAsync(RoleInput input, CancellationToken ct)
    {
        var permissions = input.Permissions.Distinct().ToList();
        var unknown = permissions.Except(Permissions.All).ToList();
        if (unknown.Count > 0) return RoleErrors.UnknownPermissions(unknown);

        var name = input.Name.Trim();
        if (await roleManager.RoleExistsAsync(name)) return RoleErrors.NameInUse(name);

        var role = new AppRole(name) { Description = input.Description?.Trim() };

        var result = await uow.ExecuteInTransactionAsync(async _ =>
        {
            var created = await roleManager.CreateAsync(role);
            if (!created.Succeeded) return Result.Failure(Error.FromIdentity(created.Errors));

            foreach (var permission in permissions)
            {
                var added = await roleManager.AddClaimAsync(role, new Claim(Permissions.ClaimType, permission));
                if (!added.Succeeded) return Result.Failure(Error.FromIdentity(added.Errors));
            }
            return Result.Success();
        }, ct);

        return result.IsFailure ? result.Error : role.Id;
    }

    /// <summary>Nombre, descripción y permisos en una sola transacción (el formulario de edición los envía juntos).</summary>
    public async Task<Result> UpdateAsync(EntityKey id, RoleInput input, CancellationToken ct)
    {
        var role = await roleManager.FindByIdAsync(id.ToInvariantString());
        if (role is null) return RoleErrors.NotFound(id);

        var newName = input.Name.Trim();
        var renaming = !string.Equals(role.Name, newName, StringComparison.OrdinalIgnoreCase);
        if (renaming && IsSystem(role.Name)) return RoleErrors.SystemRole;
        if (renaming && await roleManager.RoleExistsAsync(newName)) return RoleErrors.NameInUse(newName);

        var target = input.Permissions.Distinct().ToList();
        var unknown = target.Except(Permissions.All).ToList();
        if (unknown.Count > 0) return RoleErrors.UnknownPermissions(unknown);

        var currentClaims = (await roleManager.GetClaimsAsync(role)).Where(c => c.Type == Permissions.ClaimType).ToList();
        var toRemove = currentClaims.Where(c => !target.Contains(c.Value)).ToList();
        var toAdd = target.Except(currentClaims.Select(c => c.Value)).ToList();

        // Los usuarios del rol reciben los cambios en la siguiente validación de su cookie (Security:StampValidationMinutes).
        var result = await uow.ExecuteInTransactionAsync(async _ =>
        {
            role.Name = newName;
            role.Description = input.Description?.Trim();
            var updated = await roleManager.UpdateAsync(role);
            if (!updated.Succeeded) return Result.Failure(Error.FromIdentity(updated.Errors));

            foreach (var claim in toRemove)
            {
                var removed = await roleManager.RemoveClaimAsync(role, claim);
                if (!removed.Succeeded) return Result.Failure(Error.FromIdentity(removed.Errors));
            }
            foreach (var permission in toAdd)
            {
                var added = await roleManager.AddClaimAsync(role, new Claim(Permissions.ClaimType, permission));
                if (!added.Succeeded) return Result.Failure(Error.FromIdentity(added.Errors));
            }
            return Result.Success();
        }, ct);

        if (result.IsSuccess && (toAdd.Count > 0 || toRemove.Count > 0))
            await audit.WriteAsync(SecurityEventTypes.RolePermissionsChanged, null,
                $"Rol {role.Name}: +[{string.Join(", ", toAdd)}] -[{string.Join(", ", toRemove.Select(c => c.Value))}]", ct);
        return result;
    }

    public async Task<Result> DeleteAsync(EntityKey id, CancellationToken ct)
    {
        var role = await roleManager.FindByIdAsync(id.ToInvariantString());
        if (role is null) return RoleErrors.NotFound(id);
        if (IsSystem(role.Name)) return RoleErrors.SystemRole;
        if (await db.UserRoles.AnyAsync(ur => ur.RoleId == id, ct)) return RoleErrors.HasUsers;

        var result = await roleManager.DeleteAsync(role);
        if (!result.Succeeded) return Error.FromIdentity(result.Errors);

        await audit.WriteAsync(SecurityEventTypes.RoleDeleted, null, $"Rol {role.Name}", ct);
        return Result.Success();
    }

    public IReadOnlyList<string> GetAvailablePermissions() => Permissions.All;

    private static bool IsSystem(string? roleName)
        => roleName is not null && AppRoles.System.Contains(roleName, StringComparer.OrdinalIgnoreCase);

    private async Task<RoleDetailDto> ToDetailAsync(AppRole role)
    {
        var permissions = (await roleManager.GetClaimsAsync(role))
            .Where(c => c.Type == Permissions.ClaimType)
            .Select(c => c.Value)
            .OrderBy(v => v)
            .ToList();
        return new RoleDetailDto(role.Id, role.Name!, role.Description, IsSystem(role.Name), permissions);
    }
}
