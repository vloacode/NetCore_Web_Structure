using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using KitWeb.Application.Abstractions.Services;
using KitWeb.Application.Common.Results;
using KitWeb.Application.Features.Auth;
using KitWeb.Domain.Common;

namespace KitWeb.Infrastructure.Identity;

/// <summary>
/// Cuenta del usuario autenticado. Cambiar contraseña, email o 2FA cambia el security stamp: las sesiones de otros
/// dispositivos caen en su siguiente validación y la del navegador actual se renueva (RefreshSignInAsync).
/// </summary>
public sealed class AccountService(
    UserManager<AppUser> userManager,
    AppSignInManager signInManager,
    ICurrentUserService currentUser,
    AccountEmails emails,
    ISecurityAuditLog audit,
    IOptions<AppUrlOptions> appOptions) : IAccountService
{
    private const int RecoveryCodeCount = 10;

    public async Task<Result<UserProfileDto>> GetProfileAsync(CancellationToken ct)
    {
        var user = await GetCurrentUserAsync();
        return user is null ? AuthErrors.NotAuthenticated : await ToProfileAsync(user);
    }

    public async Task<Result> UpdateProfileAsync(ProfileInput input, CancellationToken ct)
    {
        var user = await GetCurrentUserAsync();
        if (user is null) return AuthErrors.NotAuthenticated;

        user.FirstName = input.FirstName?.Trim();
        user.LastName = input.LastName?.Trim();
        var phone = string.IsNullOrWhiteSpace(input.PhoneNumber) ? null : input.PhoneNumber.Trim();
        if (user.PhoneNumber != phone)
        {
            user.PhoneNumber = phone;
            user.PhoneNumberConfirmed = false;
        }

        var result = await userManager.UpdateAsync(user);
        return result.Succeeded ? Result.Success() : Error.FromIdentity(result.Errors);
    }

    public async Task<Result> ChangePasswordAsync(ChangePasswordInput input, CancellationToken ct)
    {
        var user = await GetCurrentUserAsync();
        if (user is null) return AuthErrors.NotAuthenticated;

        var result = await userManager.ChangePasswordAsync(user, input.CurrentPassword, input.NewPassword);
        if (!result.Succeeded)
            return result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.PasswordMismatch))
                ? AuthErrors.InvalidPassword
                : Error.FromIdentity(result.Errors);

        await signInManager.RefreshSignInAsync(user);   // este navegador sigue con sesión; los demás caen
        await audit.WriteAsync(SecurityEventTypes.PasswordChanged, user.Id, null, ct);
        await emails.SendSecurityNoticeAsync(user.Email!, "Tu contraseña fue cambiada.", ct);
        return Result.Success();
    }

    public async Task<Result> RequestEmailChangeAsync(ChangeEmailInput input, CancellationToken ct)
    {
        var user = await GetCurrentUserAsync();
        if (user is null) return AuthErrors.NotAuthenticated;

        if (!await userManager.CheckPasswordAsync(user, input.CurrentPassword))
            return AuthErrors.InvalidPassword;

        var newEmail = input.NewEmail.Trim();
        if (string.Equals(newEmail, user.Email, StringComparison.OrdinalIgnoreCase))
            return Result.Success();

        if (await userManager.FindByEmailAsync(newEmail) is not null)
            return AuthErrors.EmailInUse;

        var token = await userManager.GenerateChangeEmailTokenAsync(user, newEmail);
        await emails.SendChangeEmailAsync(user, newEmail, token, ct);   // se confirma en /Account/ConfirmEmailChange
        return Result.Success();
    }

    public async Task<Result> SignOutOtherSessionsAsync(CancellationToken ct)
    {
        var user = await GetCurrentUserAsync();
        if (user is null) return AuthErrors.NotAuthenticated;

        await userManager.UpdateSecurityStampAsync(user);
        await signInManager.RefreshSignInAsync(user);
        await audit.WriteAsync(SecurityEventTypes.SessionsRevoked, user.Id, "Cerró sus otras sesiones", ct);
        return Result.Success();
    }

    public async Task<Result<TwoFactorStatusDto>> GetTwoFactorStatusAsync(CancellationToken ct)
    {
        var user = await GetCurrentUserAsync();
        if (user is null) return AuthErrors.NotAuthenticated;

        return new TwoFactorStatusDto(
            user.TwoFactorEnabled,
            await userManager.GetAuthenticatorKeyAsync(user) is not null,
            await userManager.CountRecoveryCodesAsync(user));
    }

    public async Task<Result<TwoFactorSetupDto>> GetAuthenticatorSetupAsync(CancellationToken ct)
    {
        var user = await GetCurrentUserAsync();
        if (user is null) return AuthErrors.NotAuthenticated;
        if (user.TwoFactorEnabled) return AuthErrors.TwoFactorAlreadyEnabled;

        // La clave se crea una vez y se reutiliza mientras el usuario no termine de activar 2FA (recargar la página no la cambia).
        var key = await userManager.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrEmpty(key))
        {
            await userManager.ResetAuthenticatorKeyAsync(user);
            key = (await userManager.GetAuthenticatorKeyAsync(user))!;
        }

        var issuer = UrlEncoder.Default.Encode(appOptions.Value.AppName);
        var account = UrlEncoder.Default.Encode(user.Email!);
        var uri = $"otpauth://totp/{issuer}:{account}?secret={key}&issuer={issuer}&digits=6";

        return new TwoFactorSetupDto(FormatKey(key), uri);
    }

    public async Task<Result<RecoveryCodesDto>> EnableTwoFactorAsync(TwoFactorCodeInput input, CancellationToken ct)
    {
        var user = await GetCurrentUserAsync();
        if (user is null) return AuthErrors.NotAuthenticated;
        if (user.TwoFactorEnabled) return AuthErrors.TwoFactorAlreadyEnabled;

        var code = input.Code.Replace(" ", string.Empty, StringComparison.Ordinal).Replace("-", string.Empty, StringComparison.Ordinal);
        if (!await userManager.VerifyTwoFactorTokenAsync(user, userManager.Options.Tokens.AuthenticatorTokenProvider, code))
            return AuthErrors.InvalidTwoFactorCode;

        await userManager.SetTwoFactorEnabledAsync(user, true);
        await signInManager.RefreshSignInAsync(user);
        await audit.WriteAsync(SecurityEventTypes.TwoFactorEnabled, user.Id, null, ct);
        var codes = await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount);
        await emails.SendSecurityNoticeAsync(user.Email!, "Se activó la verificación en dos pasos en tu cuenta.", ct);

        return new RecoveryCodesDto(codes?.ToList() ?? []);
    }

    public async Task<Result> DisableTwoFactorAsync(PasswordInput input, CancellationToken ct)
    {
        var user = await GetCurrentUserAsync();
        if (user is null) return AuthErrors.NotAuthenticated;
        if (!user.TwoFactorEnabled) return AuthErrors.TwoFactorNotEnabled;

        if (!await userManager.CheckPasswordAsync(user, input.Password))
            return AuthErrors.InvalidPassword;

        await userManager.SetTwoFactorEnabledAsync(user, false);
        await userManager.ResetAuthenticatorKeyAsync(user);   // re-activar exige configurar la app de nuevo
        await signInManager.ForgetTwoFactorClientAsync();
        await signInManager.RefreshSignInAsync(user);
        await audit.WriteAsync(SecurityEventTypes.TwoFactorDisabled, user.Id, null, ct);
        await emails.SendSecurityNoticeAsync(user.Email!, "Se desactivó la verificación en dos pasos en tu cuenta.", ct);
        return Result.Success();
    }

    public async Task<Result<RecoveryCodesDto>> RegenerateRecoveryCodesAsync(PasswordInput input, CancellationToken ct)
    {
        var user = await GetCurrentUserAsync();
        if (user is null) return AuthErrors.NotAuthenticated;
        if (!user.TwoFactorEnabled) return AuthErrors.TwoFactorNotEnabled;

        // Con la contraseña, igual que al desactivar 2FA: una sesión robada no basta para llevarse los códigos.
        if (!await userManager.CheckPasswordAsync(user, input.Password))
            return AuthErrors.InvalidPassword;

        var codes = await userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount);
        await emails.SendSecurityNoticeAsync(user.Email!, "Se generaron códigos de recuperación nuevos en tu cuenta.", ct);
        return new RecoveryCodesDto(codes?.ToList() ?? []);
    }

    private async Task<AppUser?> GetCurrentUserAsync()
        => currentUser.UserId is { } id ? await userManager.FindByIdAsync(id.ToInvariantString()) : null;

    private async Task<UserProfileDto> ToProfileAsync(AppUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        return new UserProfileDto(user.Id, user.Email!, user.FirstName, user.LastName, user.PhoneNumber,
            user.EmailConfirmed, user.TwoFactorEnabled, roles.ToList());
    }

    /// <summary>"abcd efgh ijkl ..." para escribirla a mano en la app autenticadora.</summary>
    private static string FormatKey(string key)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < key.Length; i += 4)
            sb.Append(key.AsSpan(i, Math.Min(4, key.Length - i))).Append(' ');
        return sb.ToString().TrimEnd().ToLowerInvariant();
    }
}
