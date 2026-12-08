using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Catalog.Domain.Entities;

public enum IsoCurrencyStatus
{
    Current,
    Withdrawn,
    Unknown,
}

public enum IsoCurrencyClassification
{
    Currency,
    Fund,
    PreciousMetal,
    Special,
    Unknown,
}

/// <summary>
/// Moneda ISO 4217. Code es clave de negocio única; Id Guid viene de AggregateRoot.
/// OfficialName es el nombre oficial (inglés) de la fuente ISO — sólo lo escribe el sync
/// (<see cref="ApplyOfficialMetadata"/>) o el alta manual sin fuente ISO. El nombre editable por
/// admin (es/en) vive en i18n.entity_translations, no en esta entidad.
/// </summary>
public sealed class Currency : AggregateRoot
{
    public string Code { get; private set; } = null!;
    public string OfficialName { get; private set; } = null!;
    public string Symbol { get; private set; } = null!;
    public string? NumericCode { get; private set; }
    public byte? MinorUnitDigits { get; private set; }
    public IsoCurrencyStatus IsoStatus { get; private set; } = IsoCurrencyStatus.Unknown;
    public IsoCurrencyClassification Classification { get; private set; } =
        IsoCurrencyClassification.Unknown;
    public DateTimeOffset? LastSyncedAt { get; private set; }
    public string? SourceFingerprint { get; private set; }
    public bool NeedsReview { get; private set; }

    /// <summary>Independiente de IsActive: controla si se ofrece para ventas nuevas sin ocultar historial.</summary>
    public bool IsSalesEnabled { get; private set; }

    private Currency() { }

    /// <summary>Alta manual (admin), sin respaldo en la fuente ISO 4217 — p. ej. una moneda propia del negocio.</summary>
    public Currency(string code, string officialName, string symbol)
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(code), "El código es obligatorio.");
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(officialName),
            "El nombre es obligatorio."
        );
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(symbol), "El símbolo es obligatorio.");

        Code = NormalizeCode(code);
        DomainException.ThrowIf(Code.Length != 3, "El código debe ser ISO 4217 de 3 letras.");

        OfficialName = officialName.Trim();
        Symbol = symbol.Trim();
        IsoStatus = IsoCurrencyStatus.Unknown;
        Classification = IsoCurrencyClassification.Unknown;
        IsSalesEnabled = true;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>Alta desde el sync contra la fuente oficial ISO 4217.</summary>
    public static Currency CreateFromOfficial(
        string code,
        string officialName,
        string? numericCode,
        byte? minorUnitDigits,
        IsoCurrencyStatus isoStatus,
        IsoCurrencyClassification classification,
        string sourceFingerprint
    )
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(code), "El código es obligatorio.");
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(officialName),
            "El nombre oficial es obligatorio."
        );
        DomainException.ThrowIf(
            minorUnitDigits is > 4,
            "Los decimales de la moneda no pueden ser mayores a 4."
        );

        var normalizedCode = NormalizeCode(code);
        DomainException.ThrowIf(
            normalizedCode.Length != 3,
            "El código debe ser ISO 4217 de 3 letras."
        );

        return new Currency
        {
            Code = normalizedCode,
            OfficialName = officialName.Trim(),
            Symbol = normalizedCode, // placeholder editable por admin luego; ISO no trae símbolo.
            NumericCode = string.IsNullOrWhiteSpace(numericCode) ? null : numericCode.Trim(),
            MinorUnitDigits = minorUnitDigits,
            IsoStatus = isoStatus,
            Classification = classification,
            SourceFingerprint = sourceFingerprint,
            LastSyncedAt = DateTimeOffset.UtcNow,
            NeedsReview = true, // el staff cura el símbolo/nombre en es antes de habilitarla para venta.
            IsSalesEnabled = false,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
        };
    }

    /// <summary>Campo admin-owned restante en la entidad — el nombre se maneja vía i18n en la capa de aplicación.</summary>
    public void Update(string symbol)
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(symbol), "El símbolo es obligatorio.");
        Symbol = symbol.Trim();
        TouchUpdatedAt();
    }

    /// <summary>Aplica metadata ISO-owned desde el sync. Devuelve si algo cambió, para el diff/contadores.</summary>
    public bool ApplyOfficialMetadata(
        string officialName,
        string? numericCode,
        byte? minorUnitDigits,
        IsoCurrencyStatus isoStatus,
        IsoCurrencyClassification classification,
        string sourceFingerprint
    )
    {
        DomainException.ThrowIf(
            minorUnitDigits is > 4,
            "Los decimales de la moneda no pueden ser mayores a 4."
        );

        var normalizedNumericCode = string.IsNullOrWhiteSpace(numericCode)
            ? null
            : numericCode.Trim();
        var trimmedOfficialName = officialName.Trim();

        var changed =
            !string.Equals(OfficialName, trimmedOfficialName, StringComparison.Ordinal)
            || !string.Equals(NumericCode, normalizedNumericCode, StringComparison.Ordinal)
            || MinorUnitDigits != minorUnitDigits
            || IsoStatus != isoStatus
            || Classification != classification;

        OfficialName = trimmedOfficialName;
        NumericCode = normalizedNumericCode;
        MinorUnitDigits = minorUnitDigits;
        IsoStatus = isoStatus;
        Classification = classification;
        SourceFingerprint = sourceFingerprint;
        LastSyncedAt = DateTimeOffset.UtcNow;

        if (changed)
            TouchUpdatedAt();

        return changed;
    }

    public void EnableForSales() => IsSalesEnabled = true;

    public void DisableForSales() => IsSalesEnabled = false;

    public void MarkForReview() => NeedsReview = true;

    public void ResolveReview() => NeedsReview = false;

    public void Deactivate() => SoftDelete();

    public void Activate() => Restore();

    public static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();
}
