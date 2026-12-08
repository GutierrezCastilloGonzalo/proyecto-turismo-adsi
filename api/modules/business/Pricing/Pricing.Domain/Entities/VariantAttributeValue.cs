using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Pricing.Domain.Entities;

/// <summary>
/// Valor posible de un <see cref="VariantAttribute"/> (SHARED, PRIVATE, ADULT…). Es vocabulario
/// global: qué valores aplican a un tour concreto y cuánto suman lo define
/// <see cref="TourAttributeValue"/>. El nombre visible vive en i18n.
/// </summary>
public sealed class VariantAttributeValue : AggregateRoot
{
    public Guid VariantAttributeId { get; private set; }
    public VariantAttribute VariantAttribute { get; private set; } = null!;
    public string Code { get; private set; } = null!;

    private VariantAttributeValue() { }

    public VariantAttributeValue(Guid variantAttributeId, string code)
    {
        DomainException.ThrowIf(variantAttributeId == Guid.Empty, "El atributo es obligatorio.");

        VariantAttributeId = variantAttributeId;
        Code = NormalizeCode(code);
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Update(string code)
    {
        Code = NormalizeCode(code);
        TouchUpdatedAt();
    }

    public void Deactivate() => SoftDelete();

    public void Activate() => Restore();

    private static string NormalizeCode(string code)
    {
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(code),
            "El código del valor es obligatorio."
        );
        var normalized = code.Trim().ToUpperInvariant();
        DomainException.ThrowIf(
            normalized.Length > 50,
            "El código del valor no puede superar 50 caracteres."
        );
        return normalized;
    }
}
