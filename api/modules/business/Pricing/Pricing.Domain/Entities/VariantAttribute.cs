using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Pricing.Domain.Entities;

/// <summary>
/// Eje de variación reutilizable entre tours (modalidad, tipo de pasajero, nacionalidad,
/// acomodación). Solo guarda el código estable: el nombre visible vive en i18n.entity_translations,
/// igual que el resto de catálogos traducibles.
/// </summary>
public sealed class VariantAttribute : AggregateRoot
{
    public string Code { get; private set; } = null!;

    private VariantAttribute() { }

    public VariantAttribute(string code)
    {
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
            "El código del atributo es obligatorio."
        );
        var normalized = code.Trim().ToUpperInvariant();
        DomainException.ThrowIf(
            normalized.Length > 50,
            "El código del atributo no puede superar 50 caracteres."
        );
        return normalized;
    }
}
