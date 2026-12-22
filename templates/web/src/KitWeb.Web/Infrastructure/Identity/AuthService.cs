using Microsoft.AspNetCore.Identity;
using KitWeb.Application.Common.Results;
using KitWeb.Application.Common.Security;
using KitWeb.Application.Features.Auth;

namespace KitWeb.Infrastructure.Identity;

/// <summary>
/// Sesión con cookie (SignInManager) + registro y recuperación de cuenta. Las páginas de Pages/Account solo llaman a este service.
/// Nunca revela si un email existe: registro, recuperación y reenvío responden igual en ambos casos.
/// </summary>
public sealed class AuthService(
    AppSignInManager signInManager,
    UserManager<AppUser> userManager,
    AccountEmails emails,
    ISecurityAuditLog audit,
    TimeProvider clock,
    ILogger<AuthService> logger) : IAuthService
{
    public async Task<Result<LoginOutcome>> LoginAsync(LoginInput input, CancellationToken ct)
    {
        var startedAt = clock.GetTimestamp();
        var result = await LoginCoreAsync(input, ct);
        if (result.IsFailure)
            await ResponseTimeFloor.WaitAsync(clock, startedAt, ct);
        return result;
    }

    private async Task<Result<LoginOutcome>> LoginCoreAsync(LoginInput input, CancellationToken ct)
    {
        var email = input.Email.Trim();
        var user = await userManager.FindByEmailAsync(email);
        if (user?.PasswordHash is null)
            DecoyPassword.Verify(userManager, input.Password);

        if (user is null)
        {
            await audit.WriteAsync(SecurityEventTypes.LoginFailed, null, "Email no registrado", ct);
            return AuthErrors.InvalidCredentials;
        }

        // lockoutOnFailure: cada contraseña incorrecta cuenta y a la 5ª la cuenta se bloquea 15 minutos (SecurityExtensions).
        var wasLockedOut = await userManager.IsLockedOutAsync(user);
        var result = await signInManager.PasswordSignInAsync(user, input.Password, input.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            await RegisterLoginAsync(user, ct);
            return LoginOutcome.Succeeded;
        }

        if (result.RequiresTwoFactor)
            return LoginOutcome.RequiresTwoFactor;

        if (result.IsLockedOut)
        {
            await audit.WriteAsync(wasLockedOut ? SecurityEventTypes.LoginBlocked : SecurityEventTypes.AccountLocked, user.Id, null, ct);
            // Misma respuesta que una contraseña incorrecta: "bloqueada" confirmaría que el email existe. El dueño recibe un aviso.
            if (!wasLockedOut)
                await emails.SendLockedOutAsync(user, ct);
            else if (user.PasswordHash is not null)
                DecoyPassword.Verify(userManager, input.Password);
            return AuthErrors.InvalidCredentials;
        }

        if (result.IsNotAllowed)
        {
            // SignInManager rechaza ANTES de revisar la contraseña: solo se explica el motivo a quien demuestra conocerla.
            if (!await userManager.CheckPasswordAsync(user, input.Password))
            {
                await audit.WriteAsync(SecurityEventTypes.LoginFailed, user.Id, "Contraseña incorrecta", ct);
                return AuthErrors.InvalidCredentials;
            }
            return user.IsActive ? AuthErrors.EmailNotConfirmed : AuthErrors.AccountDisabled;
        }

        await audit.WriteAsync(SecurityEventTypes.LoginFailed, user.Id, "Contraseña incorrecta", ct);
        return AuthErrors.InvalidCredentials;
    }

    public async Task<Result> LoginWithTwoFactorAsync(TwoFactorInput input, bool rememberMe, CancellationToken ct)
    {
        var user = await signInManager.GetTwoFactorAuthenticationUserAsync();
        if (user is null)
            return AuthErrors.TwoFactorSessionExpired;

        var code = input.Code.Replace(" ", string.Empty, StringComparison.Ordinal).Replace("-", string.Empty, StringComparison.Ordinal);
        var result = await signInManager.TwoFactorAuthenticatorSignInAsync(code, rememberMe, input.RememberMachine);
        return await CompleteTwoFactorAsync(user, result, ct);
    }

    public async Task<Result> LoginWithRecoveryCodeAsync(RecoveryCodeInput input, CancellationToken ct)
    {
        var user = await signInManager.GetTwoFactorAuthenticationUserAsync();
        if (user is null)
            return AuthErrors.TwoFactorSessionExpired;

        var result = await signInManager.TwoFactorRecoveryCodeSignInAsync(input.Code.Replace(" ", string.Empty, StringComparison.Ordinal));
        return await CompleteTwoFactorAsync(user, result, ct);
    }

    public async Task<bool> HasPendingTwoFactorAsync() => await signInManager.GetTwoFactorAuthenticationUserAsync() is not null;

    public Task LogoutAsync() => signInManager.SignOutAsync();

    public async Task<Result> RegisterAsync(RegisterInput input, CancellationToken ct)
    {
        var startedAt = clock.GetTimestamp();
        var result = await RegisterCoreAsync(input, ct);
        await ResponseTimeFloor.WaitAsync(clock, startedAt, ct);
        return result;
    }

    private async Task<Result> RegisterCoreAsync(RegisterInput input, CancellationToken ct)
    {
        var email = input.Email.Trim();

        var user = new AppUser
        {
            UserName = email,
            Email = email,
            FirstName = input.FirstName?.Trim(),
            LastName = input.LastName?.Trim(),
            CreatedAt = clock.GetUtcNow().UtcDateTime
        };

        // La contraseña se valida ANTES de buscar el email: si no, una débil daría error solo con emails nuevos.
        foreach (var validator in userManager.PasswordValidators)
        {
            var valid = await validator.ValidateAsync(userManager, user, input.Password);
            if (!valid.Succeeded)
                return Error.FromIdentity(valid.Errors);
        }

        // No revelar si el email existe: se responde igual (y con el mismo trabajo) y se avisa al dueño real por email.
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            _ = userManager.PasswordHasher.HashPassword(user, input.Password);
            await emails.SendAccountExistsAsync(email, ct);
            return Result.Success();
        }

        var created = await userManager.CreateAsync(user, input.Password);
        if (!created.Succeeded)
            return Error.FromIdentity(created.Errors);

        await userManager.AddToRoleAsync(user, AppRoles.User);

        var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
        await emails.SendConfirmationAsync(user, token, ct);

        logger.LogInformation("Usuario registrado {UserId}", user.Id);
        return Result.Success();
    }

    public async Task<Result> ConfirmEmailAsync(string userId, string code, CancellationToken ct)
    {
        var user = await userManager.FindByIdAsync(userId);
        var token = AccountEmails.DecodeToken(code);
        if (user is null || token is null)
            return AuthErrors.InvalidToken;

        if (user.EmailConfirmed)
            return Result.Success();

        var result = await userManager.ConfirmEmailAsync(user, token);
        return result.Succeeded ? Result.Success() : AuthErrors.InvalidToken;
    }

    public async Task<Result> ResendConfirmationAsync(EmailInput input, CancellationToken ct)
    {
        var startedAt = clock.GetTimestamp();
        var result = await ResendConfirmationCoreAsync(input, ct);
        await ResponseTimeFloor.WaitAsync(clock, startedAt, ct);
        return result;
    }

    private async Task<Result> ResendConfirmationCoreAsync(EmailInput input, CancellationToken ct)
    {
        var user = await userManager.FindByEmailAsync(input.Email.Trim());
        if (user is { EmailConfirmed: false, IsActive: true })
        {
            var token = await userManager.GenerateEmailConfirmationTokenAsync(user);
            await emails.SendConfirmationAsync(user, token, ct);
        }
        return Result.Success();   // siempre éxito: no revela existencia
    }

    public async Task<Result> ForgotPasswordAsync(EmailInput input, CancellationToken ct)
    {
        var startedAt = clock.GetTimestamp();
        var result = await ForgotPasswordCoreAsync(input, ct);
        await ResponseTimeFloor.WaitAsync(clock, startedAt, ct);
        return result;
    }

    private async Task<Result> ForgotPasswordCoreAsync(EmailInput input, CancellationToken ct)
    {
        var user = await userManager.FindByEmailAsync(input.Email.Trim());
        if (user is { IsActive: true })
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            await emails.SendPasswordResetAsync(user, token, ct);
        }
        return Result.Success();   // misma respuesta exista o no el email
    }

    public async Task<Result> ResetPasswordAsync(ResetPasswordInput input, CancellationToken ct)
    {
        var user = await userManager.FindByEmailAsync(input.Email.Trim());
        var token = AccountEmails.DecodeToken(input.Code);
        if (user is null || token is null)
            return AuthErrors.InvalidToken;

        var result = await userManager.ResetPasswordAsync(user, token, input.Password);   // también cambia el security stamp
        if (!result.Succeeded)
            return result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken))
                ? AuthErrors.InvalidToken
                : Error.FromIdentity(result.Errors);

        // Quien recibió el enlace en su buzón demostró ser dueño del email.
        if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            await userManager.UpdateAsync(user);
        }

        await userManager.ResetAccessFailedCountAsync(user);
        // Libera el bloqueo automático por intentos, nunca el que puso un administrador (dura más que el automático).
        if (user.LockoutEnd is { } end && end <= clock.GetUtcNow() + userManager.Options.Lockout.DefaultLockoutTimeSpan)
            await userManager.SetLockoutEndDateAsync(user, null);
        await audit.WriteAsync(SecurityEventTypes.PasswordReset, user.Id, null, ct);
        await emails.SendSecurityNoticeAsync(user.Email!, "Tu contraseña fue restablecida. Si no fuiste tú, contacta soporte.", ct);
        return Result.Success();
    }

    public async Task<Result> ConfirmEmailChangeAsync(string userId, string email, string code, CancellationToken ct)
    {
        var user = await userManager.FindByIdAsync(userId);
        var token = AccountEmails.DecodeToken(code);
        if (user is null || token is null)
            return AuthErrors.InvalidToken;

        var oldEmail = user.Email;
        var changed = await userManager.ChangeEmailAsync(user, email, token);   // cambia el security stamp: cierra las demás sesiones
        if (!changed.Succeeded)
            return AuthErrors.InvalidToken;

        // El UserName se mantiene igual al email.
        var renamed = await userManager.SetUserNameAsync(user, email);
        if (!renamed.Succeeded)
            return Error.FromIdentity(renamed.Errors);

        await audit.WriteAsync(SecurityEventTypes.EmailChanged, user.Id, null, ct);
        if (oldEmail is not null)
            await emails.SendSecurityNoticeAsync(oldEmail, $"El email de tu cuenta cambió a {email}.", ct);

        // Si el usuario tenía sesión abierta en este navegador, se renueva con el email nuevo.
        if (signInManager.Context.User.Identity?.IsAuthenticated == true)
            await signInManager.RefreshSignInAsync(user);
        return Result.Success();
    }

    private async Task<Result> CompleteTwoFactorAsync(AppUser user, SignInResult result, CancellationToken ct)
    {
        if (result.Succeeded)
        {
            await RegisterLoginAsync(user, ct);
            return Result.Success();
        }

        if (result.IsLockedOut)
        {
            await audit.WriteAsync(SecurityEventTypes.AccountLocked, user.Id, "Código de 2FA incorrecto", ct);
            return AuthErrors.LockedOut;
        }

        await audit.WriteAsync(SecurityEventTypes.TwoFactorFailed, user.Id, "Código de 2FA incorrecto", ct);
        return AuthErrors.InvalidTwoFactorCode;
    }

    private async Task RegisterLoginAsync(AppUser user, CancellationToken ct)
    {
        user.LastLoginAt = clock.GetUtcNow().UtcDateTime;
        await userManager.UpdateAsync(user);
        await audit.WriteAsync(SecurityEventTypes.LoginSucceeded, user.Id, null, ct);
    }
}
