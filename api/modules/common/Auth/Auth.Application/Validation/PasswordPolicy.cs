using FluentValidation;

namespace Auth.Application.Validation;

public static class PasswordPolicy
{
    /// <summary>Mín. 8, máx. 128, mayúscula, minúscula y dígito.</summary>
    public static IRuleBuilderOptions<T, string> ApplyPasswordPolicy<T>(
        this IRuleBuilder<T, string> rule
    ) =>
        rule.NotEmpty()
            .MinimumLength(8)
            .MaximumLength(128)
            .Matches("[A-Z]")
            .WithMessage("La contraseña debe incluir al menos una mayúscula.")
            .Matches("[a-z]")
            .WithMessage("La contraseña debe incluir al menos una minúscula.")
            .Matches("[0-9]")
            .WithMessage("La contraseña debe incluir al menos un dígito.");
}
