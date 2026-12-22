using KitWeb.Application.Common.Paging;
using KitWeb.Application.Common.Results;

namespace KitWeb.Application.Features.Auth;

// Los formularios se enlazan con [BindProperty] desde las páginas: clases con propiedades { get; set; }.
// Las etiquetas visibles van en la vista; los nombres de campo de los mensajes, en los validadores (WithName).

// =====================  Formularios: autenticación (anónimos)  =====================

public sealed class RegisterInput
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
}

public sealed class LoginInput
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool RememberMe { get; set; }
}

public sealed class TwoFactorInput
{
    public string Code { get; set; } = string.Empty;
    public bool RememberMachine { get; set; }
}

public sealed class RecoveryCodeInput
{
    public string Code { get; set; } = string.Empty;
}

public sealed class EmailInput
{
    public string Email { get; set; } = string.Empty;
}

public sealed class ResetPasswordInput
{
    public string Email { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
}

public enum LoginOutcome
{
    Succeeded = 0,
    RequiresTwoFactor = 1
}

// =====================  Formularios y DTOs: cuenta del usuario autenticado  =====================

public sealed record UserProfileDto(
    EntityKey Id, string Email, string? FirstName, string? LastName, string? PhoneNumber,
    bool EmailConfirmed, bool TwoFactorEnabled, IReadOnlyList<string> Roles);

public sealed class ProfileInput
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? PhoneNumber { get; set; }
}

public sealed class ChangePasswordInput
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class ChangeEmailInput
{
    public string NewEmail { get; set; } = string.Empty;
    public string CurrentPassword { get; set; } = string.Empty;
}

public sealed class TwoFactorCodeInput
{
    public string Code { get; set; } = string.Empty;
}

public sealed class PasswordInput
{
    public string Password { get; set; } = string.Empty;
}

public sealed record TwoFactorStatusDto(bool IsEnabled, bool HasAuthenticator, int RecoveryCodesLeft);
public sealed record TwoFactorSetupDto(string SharedKey, string AuthenticatorUri);
public sealed record RecoveryCodesDto(IReadOnlyList<string> RecoveryCodes);

// =====================  Administración  =====================

/// <summary>Filtros de la lista de usuarios (formulario GET: la URL se puede compartir).</summary>
public sealed class UserFilter : PaginationParams
{
    public string? Search { get; set; }
    public bool? IsActive { get; set; }
    public string? Role { get; set; }
}

public sealed record UserSummaryDto(EntityKey Id, string Email, string FullName, bool IsActive, bool EmailConfirmed,
    bool IsLockedOut, IReadOnlyList<string> Roles);

public sealed record UserDetailDto(EntityKey Id, string Email, string? FirstName, string? LastName, string? PhoneNumber,
    bool IsActive, bool EmailConfirmed, bool TwoFactorEnabled, DateTimeOffset? LockoutEnd, int AccessFailedCount,
    DateTime CreatedAt, DateTime? LastLoginAt, IReadOnlyList<string> Roles)
{
    public bool IsLockedOut(DateTimeOffset now) => LockoutEnd is { } end && end > now;
}

public sealed class CreateUserInput
{
    public string Email { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public List<string> Roles { get; set; } = [];
}

public sealed record RoleDto(EntityKey Id, string Name, string? Description, int UserCount, bool IsSystem);
public sealed record RoleDetailDto(EntityKey Id, string Name, string? Description, bool IsSystem, IReadOnlyList<string> Permissions);

public sealed class RoleInput
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<string> Permissions { get; set; } = [];
}

// =====================  Errores  =====================

public static class AuthErrors
{
    public static readonly Error InvalidCredentials = Error.Unauthorized("Auth.InvalidCredentials", "Email o contraseña incorrectos. Tras varios intentos fallidos, el acceso se bloquea unos minutos.");
    public static readonly Error LockedOut = Error.Forbidden("Auth.LockedOut", "Cuenta bloqueada temporalmente por intentos fallidos. Intente más tarde.");
    public static readonly Error AccountDisabled = Error.Forbidden("Auth.AccountDisabled", "La cuenta está desactivada.");
    public static readonly Error EmailNotConfirmed = Error.Forbidden("Auth.EmailNotConfirmed", "Debe confirmar su email antes de iniciar sesión.");
    public static readonly Error TwoFactorSessionExpired = Error.Unauthorized("Auth.TwoFactorSessionExpired", "La verificación expiró. Inicie sesión de nuevo.");
    public static readonly Error InvalidTwoFactorCode = Error.Validation("Auth.InvalidTwoFactorCode", "Código de verificación inválido.");
    public static readonly Error InvalidToken = Error.Validation("Auth.InvalidToken", "El enlace es inválido o expiró.");
    public static readonly Error InvalidPassword = Error.Validation("Auth.InvalidPassword", "La contraseña actual es incorrecta.");
    public static readonly Error EmailInUse = Error.Conflict("Auth.EmailInUse", "Ese email ya está en uso.");
    public static readonly Error TwoFactorNotEnabled = Error.Validation("Auth.TwoFactorNotEnabled", "La verificación en dos pasos no está activa.");
    public static readonly Error TwoFactorAlreadyEnabled = Error.Conflict("Auth.TwoFactorAlreadyEnabled", "La verificación en dos pasos ya está activa.");
    public static readonly Error NotAuthenticated = Error.Unauthorized("Auth.NotAuthenticated", "No autenticado.");
}

public static class UserAdminErrors
{
    public static Error NotFound(EntityKey id) => Error.NotFound("User.NotFound", $"No existe el usuario {id}.");
    public static Error RolesNotFound(IEnumerable<string> roles) => Error.Validation("User.RolesNotFound", $"Roles inexistentes: {string.Join(", ", roles)}.");
    public static readonly Error CannotModifySelf = Error.Validation("User.CannotModifySelf", "No puede aplicar esta acción sobre su propia cuenta.");
}

public static class RoleErrors
{
    public static Error NotFound(EntityKey id) => Error.NotFound("Role.NotFound", $"No existe el rol {id}.");
    public static Error NameInUse(string name) => Error.Conflict("Role.NameInUse", $"Ya existe el rol '{name}'.");
    public static Error UnknownPermissions(IEnumerable<string> p) => Error.Validation("Role.UnknownPermissions", $"Permisos inexistentes: {string.Join(", ", p)}.");
    public static readonly Error SystemRole = Error.Validation("Role.SystemRole", "Los roles de sistema no se pueden renombrar ni eliminar.");
    public static readonly Error HasUsers = Error.Conflict("Role.HasUsers", "El rol tiene usuarios asignados.");
}

// =====================  Servicios  =====================

/// <summary>Inicio y cierre de sesión con cookie (SignInManager), registro y recuperación de cuenta.</summary>
public interface IAuthService
{
    Task<Result<LoginOutcome>> LoginAsync(LoginInput input, CancellationToken ct);
    Task<Result> LoginWithTwoFactorAsync(TwoFactorInput input, bool rememberMe, CancellationToken ct);
    Task<Result> LoginWithRecoveryCodeAsync(RecoveryCodeInput input, CancellationToken ct);
    Task<bool> HasPendingTwoFactorAsync();
    Task LogoutAsync();
    Task<Result> RegisterAsync(RegisterInput input, CancellationToken ct);
    Task<Result> ConfirmEmailAsync(string userId, string code, CancellationToken ct);
    Task<Result> ResendConfirmationAsync(EmailInput input, CancellationToken ct);
    Task<Result> ForgotPasswordAsync(EmailInput input, CancellationToken ct);
    Task<Result> ResetPasswordAsync(ResetPasswordInput input, CancellationToken ct);
    Task<Result> ConfirmEmailChangeAsync(string userId, string email, string code, CancellationToken ct);
}

/// <summary>Operaciones del usuario autenticado sobre su propia cuenta.</summary>
public interface IAccountService
{
    Task<Result<UserProfileDto>> GetProfileAsync(CancellationToken ct);
    Task<Result> UpdateProfileAsync(ProfileInput input, CancellationToken ct);
    Task<Result> ChangePasswordAsync(ChangePasswordInput input, CancellationToken ct);
    Task<Result> RequestEmailChangeAsync(ChangeEmailInput input, CancellationToken ct);
    Task<Result> SignOutOtherSessionsAsync(CancellationToken ct);
    Task<Result<TwoFactorStatusDto>> GetTwoFactorStatusAsync(CancellationToken ct);
    Task<Result<TwoFactorSetupDto>> GetAuthenticatorSetupAsync(CancellationToken ct);
    Task<Result<RecoveryCodesDto>> EnableTwoFactorAsync(TwoFactorCodeInput input, CancellationToken ct);
    Task<Result> DisableTwoFactorAsync(PasswordInput input, CancellationToken ct);
    Task<Result<RecoveryCodesDto>> RegenerateRecoveryCodesAsync(PasswordInput input, CancellationToken ct);
}

public interface IUserAdminService
{
    Task<Result<PagedResult<UserSummaryDto>>> GetPagedAsync(UserFilter filter, CancellationToken ct);
    Task<Result<UserDetailDto>> GetByIdAsync(EntityKey id, CancellationToken ct);
    Task<Result<EntityKey>> CreateAsync(CreateUserInput input, CancellationToken ct);
    Task<Result> LockAsync(EntityKey id, DateTimeOffset? until, CancellationToken ct);
    Task<Result> UnlockAsync(EntityKey id, CancellationToken ct);
    Task<Result> SetActiveAsync(EntityKey id, bool isActive, CancellationToken ct);
    Task<Result> SetRolesAsync(EntityKey id, IReadOnlyList<string> roles, CancellationToken ct);
    Task<Result> SendPasswordResetAsync(EntityKey id, CancellationToken ct);
    Task<Result> RevokeSessionsAsync(EntityKey id, CancellationToken ct);
    Task<IReadOnlyList<string>> GetRoleNamesAsync(CancellationToken ct);
}

public interface IRoleService
{
    Task<Result<IReadOnlyList<RoleDto>>> GetAllAsync(CancellationToken ct);
    Task<Result<RoleDetailDto>> GetByIdAsync(EntityKey id, CancellationToken ct);
    Task<Result<EntityKey>> CreateAsync(RoleInput input, CancellationToken ct);
    Task<Result> UpdateAsync(EntityKey id, RoleInput input, CancellationToken ct);
    Task<Result> DeleteAsync(EntityKey id, CancellationToken ct);
    IReadOnlyList<string> GetAvailablePermissions();
}
