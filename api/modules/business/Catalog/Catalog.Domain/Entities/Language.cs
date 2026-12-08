using System.Text.RegularExpressions;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Catalog.Domain.Entities;

/// <summary>
/// Idioma del catálogo. Code es clave de negocio única en formato ISO 639-1 / BCP 47.
/// Exactamente un idioma tiene IsDefault = true en toda la tabla.
/// </summary>
public sealed class Language : AggregateRoot
{
    private static readonly Regex CodePattern = new(
        "^[a-z]{2}(-[A-Z]{2})?$",
        RegexOptions.Compiled
    );

    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public bool IsDefault { get; private set; }

    private Language() { }

    public Language(string code, string name, bool isDefault = false)
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(code), "El código es obligatorio.");
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(name), "El nombre es obligatorio.");

        Code = NormalizeCode(code);
        DomainException.ThrowIf(
            !CodePattern.IsMatch(Code),
            "El código debe ser ISO 639-1 / BCP 47, como 'es', 'en' o 'pt-BR'."
        );

        Name = name.Trim();
        IsDefault = isDefault;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Update(string name)
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(name), "El nombre es obligatorio.");

        Name = name.Trim();
        TouchUpdatedAt();
    }

    /// <summary>Marca este idioma como el predeterminado. Idempotente.</summary>
    public void MarkAsDefault()
    {
        DomainException.ThrowIf(
            !IsActive,
            "Un idioma archivado no puede ser el idioma por defecto."
        );

        if (IsDefault)
            return;

        IsDefault = true;
        TouchUpdatedAt();
    }

    /// <summary>Le quita la marca de predeterminado. Idempotente.</summary>
    public void ClearDefault()
    {
        if (!IsDefault)
            return;

        IsDefault = false;
        TouchUpdatedAt();
    }

    /// <summary>
    /// Sin esta guarda, un idioma por defecto archivado seguiría ocupando el único slot
    /// del índice parcial y ningún otro idioma podría tomar su lugar.
    /// </summary>
    public override void SoftDelete()
    {
        DomainException.ThrowIf(IsDefault, "El idioma por defecto no se puede desactivar.");
        base.SoftDelete();
    }

    public void Deactivate() => SoftDelete();

    public void Activate() => Restore();

    /// <summary>
    /// Canonicaliza a BCP 47: subtag de idioma en minúscula, subtag de región en mayúscula.
    /// 'PT-br', 'pt-br' y 'PT-BR' devuelven los tres 'pt-BR'.
    /// A diferencia de Currency.NormalizeCode, NO pasa todo a mayúsculas: el casing tiene que
    /// coincidir con TranslatableRegistry del módulo I18n.
    /// </summary>
    public static string NormalizeCode(string code)
    {
        var trimmed = code.Trim();
        var dash = trimmed.IndexOf('-');

        if (dash < 0)
            return trimmed.ToLowerInvariant();

        var language = trimmed[..dash].ToLowerInvariant();
        var region = trimmed[(dash + 1)..].ToUpperInvariant();
        return $"{language}-{region}";
    }
}
