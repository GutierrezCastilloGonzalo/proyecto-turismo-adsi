using IdentityLookup.Domain.Enums;

namespace IdentityLookup.Domain.ValueObjects;

/// <summary>
/// Value object for <see cref="EstablishmentType"/> enum.
/// Code matches SUNAT Form 2046 "Tipo de Establecimiento" (two-letter code).
/// <see cref="SunatAliases"/> contiene las abreviaciones que SUNAT usa en la consulta RUC
/// (ej. "OF. OF.ADMINIST.", "LO. L. COMERCIAL") para hacer match fuzzy desde scraping/API.
/// Fuente: docs/establecimientos-fiscales-i-2046.pdf
/// </summary>
public record EstablishmentTypeInfo : IEnumValueObject<EstablishmentType>
{
    public required EstablishmentType Value { get; init; }
    public required WordForms Label { get; init; }
    public required string Code { get; init; }
    public required string Description { get; init; }

    /// <summary>
    /// Fragmentos que SUNAT usa en la consulta RUC para identificar este tipo.
    /// El match se hace con <c>Contains</c> (case-insensitive) sobre el raw string.
    /// Ej: "OF. OF.ADMINIST." contiene "OF.ADMINIST" → <see cref="EstablishmentType.AdministrativeOffice"/>.
    /// </summary>
    public required IReadOnlyList<string> SunatAliases { get; init; }

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    private EstablishmentTypeInfo(
        EstablishmentType value,
        WordForms label,
        string code,
        string description,
        params string[] sunatAliases
    )
    {
        Value = value;
        Label = label;
        Code = code;
        Description = description;
        SunatAliases = sunatAliases;
    }

    private static readonly Dictionary<EstablishmentType, EstablishmentTypeInfo> Items = new()
    {
        [EstablishmentType.HeadOffice] = new(
            EstablishmentType.HeadOffice,
            new WordForms("Casa Matriz"),
            "MA",
            "Lugar donde la empresa centraliza las operaciones realizadas por sus sucursales y/o agencias.",
            "CASA MATRIZ",
            "DOMICILIO FISCAL"
        ),
        [EstablishmentType.Branch] = new(
            EstablishmentType.Branch,
            new WordForms("Sucursal"),
            "SU",
            "Local descentralizado de la empresa encargado de las operaciones en una determinada ubicación geográfica.",
            "SUCURSAL"
        ),
        [EstablishmentType.Agency] = new(
            EstablishmentType.Agency,
            new WordForms("Agencia"),
            "AG",
            "Local de la empresa que debe reportar sus operaciones a la Casa Matriz o Sucursal a donde depende.",
            "AGENCIA"
        ),
        [EstablishmentType.CommercialPremises] = new(
            EstablishmentType.CommercialPremises,
            new WordForms("Local Comercial o de Servicios"),
            "LO",
            "Donde el contribuyente lleva a cabo sus actividades comerciales o de servicios.",
            "L. COMERCIAL",
            "L.COMERCIAL",
            "LOCAL COMERCIAL"
        ),
        [EstablishmentType.ProductionSite] = new(
            EstablishmentType.ProductionSite,
            new WordForms("Sede Productiva"),
            "PR",
            "Donde se realiza el proceso productivo de los bienes que comercializa la empresa.",
            "SEDE PRODUCT",
            "SEDE PRODUCTIVA"
        ),
        [EstablishmentType.Warehouse] = new(
            EstablishmentType.Warehouse,
            new WordForms("Depósito (Almacén)"),
            "DE",
            "Lugar destinado para almacenar mercadería.",
            "DEPOSITO",
            "ALMACEN",
            "ALMACÉN"
        ),
        [EstablishmentType.AdministrativeOffice] = new(
            EstablishmentType.AdministrativeOffice,
            new WordForms("Oficina Administrativa"),
            "OF",
            "Lugar donde se encuentra la mayor parte de la dirección de la empresa.",
            "OF.ADMINIST",
            "OFICINA ADMINISTRATIVA"
        ),
    };

    public static EstablishmentTypeInfo From(EstablishmentType value) => Items[value];

    public static IReadOnlyCollection<EstablishmentTypeInfo> All => Items.Values;

    /// <summary>
    /// Parsea el raw string de SUNAT (ej. "OF. OF.ADMINIST.", "LO. L. COMERCIAL") a un
    /// <see cref="EstablishmentType"/>. Usa match por <c>Contains</c> sobre los aliases,
    /// luego fallback por prefijo de 2 letras (código Form 2046).
    /// Retorna <c>null</c> si no se reconoce.
    /// </summary>
    public static EstablishmentType? ParseFromSunatRaw(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        var upper = raw.Trim().ToUpperInvariant();

        // 1. Match por alias (más específico).
        foreach (var (type, info) in Items)
        {
            foreach (var alias in info.SunatAliases)
            {
                if (upper.Contains(alias, StringComparison.Ordinal))
                    return type;
            }
        }

        // 2. Fallback: prefijo de 2 letras (código Form 2046).
        if (upper.Length >= 2)
        {
            var prefix = upper[..2];
            foreach (var (type, info) in Items)
            {
                if (info.Code == prefix)
                    return type;
            }
        }

        return null;
    }
}
