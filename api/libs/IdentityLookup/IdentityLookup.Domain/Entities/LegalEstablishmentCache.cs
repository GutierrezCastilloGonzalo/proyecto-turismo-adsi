using IdentityLookup.Domain.Enums;

namespace IdentityLookup.Domain.Entities;

/// <summary>
/// Cache de establecimientos (domicilio fiscal + anexos) consultados desde SUNAT.
/// Asociado a un <see cref="SunatContributorCache"/> (contribuyente).
/// Se usa como lookup adicional — no se consulta en el flujo principal de
/// <see cref="Services.IRucLookupService.FetchByRucAsync"/>. El consumidor downstream
/// (ej. IssuerEstablishment) lee esta cache para poblar/actualizar datos reales.
/// </summary>
public class LegalEstablishmentCache : IdentityLookupEntity
{
    /// <summary>Código de establecimiento SUNAT (4 dígitos: "0000" domicilio fiscal, "0001"+ anexos).</summary>
    public string SunatCode { get; private set; } = null!;

    /// <summary>Discrimina domicilio fiscal (0000) de establecimiento anexo (0001+).</summary>
    public EstablishmentCategory Category { get; private set; }

    /// <summary>Tipo de establecimiento normalizado (Form 2046). Null si no se reconoció la abreviación.</summary>
    public EstablishmentType? EstablishmentType { get; private set; }

    /// <summary>Tipo de establecimiento raw tal como viene de SUNAT (ej. "OF. OF.ADMINIST.", "DOMICILIO FISCAL").</summary>
    public string? EstablishmentTypeRaw { get; private set; }

    /// <summary>Dirección abreviada.</summary>
    public string? Address { get; private set; }

    /// <summary>Dirección completa con departamento/provincia/distrito.</summary>
    public string? FullAddress { get; private set; }

    public string? Department { get; private set; }
    public string? Province { get; private set; }
    public string? District { get; private set; }

    /// <summary>Código ubigeo SUNAT (6 dígitos, ej. "040110").</summary>
    public string? UbigeoSunat { get; private set; }

    /// <summary>Actividad económica del establecimiento (código CIIU o descripción).</summary>
    public string? EconomicActivity { get; private set; }

    public Guid SunatContributorCacheId { get; private set; }
    public SunatContributorCache SunatContributorCache { get; private set; } = null!;

    private LegalEstablishmentCache() { }

    public LegalEstablishmentCache(
        string sunatCode,
        EstablishmentCategory category,
        EstablishmentType? establishmentType,
        string? establishmentTypeRaw,
        string? address,
        string? fullAddress,
        string? department,
        string? province,
        string? district,
        string? ubigeoSunat,
        string? economicActivity,
        Guid sunatContributorCacheId
    )
    {
        SunatCode = sunatCode.Trim();
        Category = category;
        EstablishmentType = establishmentType;
        EstablishmentTypeRaw = establishmentTypeRaw?.Trim();
        Address = address?.Trim();
        FullAddress = fullAddress?.Trim();
        Department = department?.Trim();
        Province = province?.Trim();
        District = district?.Trim();
        UbigeoSunat = ubigeoSunat?.Trim();
        EconomicActivity = economicActivity?.Trim();
        SunatContributorCacheId = sunatContributorCacheId;
    }
}
