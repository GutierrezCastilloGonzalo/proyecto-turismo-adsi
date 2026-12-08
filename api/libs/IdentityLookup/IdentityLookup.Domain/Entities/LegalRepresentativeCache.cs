namespace IdentityLookup.Domain.Entities;

/// <summary>
/// Cache de representantes legales consultados desde SUNAT.
/// Asociado a un SunatContributorCache (contribuyente).
/// </summary>
public class LegalRepresentativeCache : IdentityLookupEntity
{
    public string? DocumentType { get; private set; }
    public string? DocumentNumber { get; private set; }
    public string? Name { get; private set; }
    public string? Position { get; private set; }
    public string? DateFrom { get; private set; }

    public Guid SunatContributorCacheId { get; private set; }
    public SunatContributorCache SunatContributorCache { get; private set; } = null!;

    private LegalRepresentativeCache() { }

    public LegalRepresentativeCache(
        string? documentType,
        string? documentNumber,
        string? name,
        string? position,
        string? dateFrom,
        Guid sunatContributorCacheId
    )
    {
        DocumentType = documentType?.Trim();
        DocumentNumber = documentNumber?.Trim();
        Name = name?.Trim();
        Position = position?.Trim();
        DateFrom = dateFrom?.Trim();
        SunatContributorCacheId = sunatContributorCacheId;
    }
}
