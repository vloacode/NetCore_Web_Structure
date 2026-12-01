using FluentValidation;

namespace KitWeb.Application.Features.Auth;

// La complejidad de contraseña la aplica Identity (IdentityOptions.Password);
// aquí solo se valida forma y presencia antes de tocar la BD. WithName da el nombre del campo en los mensajes.

public sealed class RegisterInputValidator : AbstractValidator<RegisterInput>
{
    public RegisterInputValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256).WithName("Email");
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(128).WithName("Contraseña");
        RuleFor(x => x.ConfirmPassword).Equal(x => x.Password).WithMessage("Las contraseñas no coinciden.");
        RuleFor(x => x.FirstName).MaximumLength(100).WithName("Nombre");
        RuleFor(x => x.LastName).MaximumLength(100).WithName("Apellido");
    }
}

public sealed class LoginInputValidator : AbstractValidator<LoginInput>
{
    public LoginInputValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().WithName("Email");
        RuleFor(x => x.Password).NotEmpty().WithName("Contraseña");
    }
}

public sealed class TwoFactorInputValidator : AbstractValidator<TwoFactorInput>
{
    public TwoFactorInputValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(10).WithName("Código");
}

public sealed class RecoveryCodeInputValidator : AbstractValidator<RecoveryCodeInput>
{
    public RecoveryCodeInputValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(20).WithName("Código de recuperación");
}

public sealed class EmailInputValidator : AbstractValidator<EmailInput>
{
    public EmailInputValidator() => RuleFor(x => x.Email).NotEmpty().EmailAddress().WithName("Email");
}

public sealed class ResetPasswordInputValidator : AbstractValidator<ResetPasswordInput>
{
    public ResetPasswordInputValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().WithName("Email");
        RuleFor(x => x.Code).NotEmpty().WithMessage("El enlace es inválido o expiró.");
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(128).WithName("Contraseña");
        RuleFor(x => x.ConfirmPassword).Equal(x => x.Password).WithMessage("Las contraseñas no coinciden.");
    }
}

public sealed class ProfileInputValidator : AbstractValidator<ProfileInput>
{
    public ProfileInputValidator()
    {
        RuleFor(x => x.FirstName).MaximumLength(100).WithName("Nombre");
        RuleFor(x => x.LastName).MaximumLength(100).WithName("Apellido");
        RuleFor(x => x.PhoneNumber).MaximumLength(30).WithName("Teléfono");
    }
}

public sealed class ChangePasswordInputValidator : AbstractValidator<ChangePasswordInput>
{
    public ChangePasswordInputValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().WithName("Contraseña actual");
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(8).MaximumLength(128).WithName("Nueva contraseña")
            .NotEqual(x => x.CurrentPassword).WithMessage("La nueva contraseña debe ser distinta a la actual.");
        RuleFor(x => x.ConfirmPassword).Equal(x => x.NewPassword).WithMessage("Las contraseñas no coinciden.");
    }
}

public sealed class ChangeEmailInputValidator : AbstractValidator<ChangeEmailInput>
{
    public ChangeEmailInputValidator()
    {
        RuleFor(x => x.NewEmail).NotEmpty().EmailAddress().MaximumLength(256).WithName("Nuevo email");
        RuleFor(x => x.CurrentPassword).NotEmpty().WithName("Contraseña actual");
    }
}

public sealed class TwoFactorCodeInputValidator : AbstractValidator<TwoFactorCodeInput>
{
    public TwoFactorCodeInputValidator() => RuleFor(x => x.Code).NotEmpty().MaximumLength(10).WithName("Código");
}

public sealed class PasswordInputValidator : AbstractValidator<PasswordInput>
{
    public PasswordInputValidator() => RuleFor(x => x.Password).NotEmpty().WithName("Contraseña");
}

public sealed class CreateUserInputValidator : AbstractValidator<CreateUserInput>
{
    public CreateUserInputValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256).WithName("Email");
        RuleFor(x => x.FirstName).MaximumLength(100).WithName("Nombre");
        RuleFor(x => x.LastName).MaximumLength(100).WithName("Apellido");
    }
}

public sealed class RoleInputValidator : AbstractValidator<RoleInput>
{
    public RoleInputValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(50).Matches("^[A-Za-z0-9_-]+$")
            .WithName("Nombre").WithMessage("El nombre solo admite letras, números, guion y guion bajo (máximo 50).");
        RuleFor(x => x.Description).MaximumLength(250).WithName("Descripción");
    }
}
