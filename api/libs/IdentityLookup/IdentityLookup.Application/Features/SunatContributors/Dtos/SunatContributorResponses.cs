namespace IdentityLookup.Application.Features.SunatContributors;

/// <summary>
/// Snapshot de representante legal proveniente del cache SUNAT. Distinto del response de
/// dominio <c>People.Application.Features.LegalRepresentatives.LegalRepresentativeResponse</c>:
/// éste es lo que el scrape SUNAT devuelve (flat, sin Person resolved); el de People es
/// el agregado del módulo con FK a Person.
/// </summary>
public record SunatLegalRepresentativeSnapshot(
    Guid Id,
    string? DocumentType,
    string? DocumentNumber,
    string? Name,
    string? Position,
    string? DateFrom
);

/// <summary>
/// Snapshot de establecimiento (domicilio fiscal o anexo) proveniente del cache SUNAT.
/// </summary>
public record SunatEstablishmentSnapshot(
    Guid Id,
    string SunatCode,
    IdentityLookup.Domain.ValueObjects.EstablishmentCategoryInfo Category,
    IdentityLookup.Domain.ValueObjects.EstablishmentTypeInfo? EstablishmentType,
    string? EstablishmentTypeRaw,
    string? Address,
    string? FullAddress,
    string? Department,
    string? Province,
    string? District,
    string? UbigeoSunat,
    string? EconomicActivity
);

public record SunatContributorResponse(
    Guid Id,
    string Ruc,
    string? BusinessName,
    string? Address,
    string? FullAddress,
    string? Status,
    string? Condition,
    string? Department,
    string? Province,
    string? District,
    string? UbigeoSunat,
    string? IsWithholdingAgent,
    string? IsPerceptionAgent,
    string? IsFuelPerceptionAgent,
    string? IsGoodTaxpayer,
    List<SunatLegalRepresentativeSnapshot> LegalRepresentatives,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);
