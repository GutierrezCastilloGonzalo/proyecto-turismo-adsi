using IdentityLookup.Domain.Entities;
using IdentityLookup.Domain.ValueObjects;

namespace IdentityLookup.Domain.Services;

public interface IRucLookupService
{
    /// <summary>
    /// Obtiene los datos de un contribuyente por RUC.
    /// Intenta con scraping de SUNAT primero, luego API Peru como fallback.
    /// Retorna null si no puede resolverlo.
    ///
    /// Side-effect interno: para RUC de persona natural (10/15/17), el scraping captura el
    /// campo "Tipo de Documento" de la ficha y pobla el <c>NaturalPersonCache</c> (RENIEC cache)
    /// directamente desde el service. Esto es transparente al caller — el próximo lookup por
    /// DNI del mismo ciudadano será un cache hit sin golpear RENIEC.
    /// </summary>
    Task<SunatContributorCache?> FetchByRucAsync(string ruc, CancellationToken ct = default);

    /// <summary>
    /// Obtiene los establecimientos anexos del contribuyente desde API Peru.
    /// El scraping SUNAT requiere una segunda request; API Peru lo expone en un endpoint dedicado.
    /// Retorna lista vacía si no hay datos o el plan de API Peru no soporta el endpoint.
    /// </summary>
    Task<List<EstablishmentLookupResult>> FetchEstablishmentsAsync(
        string ruc,
        CancellationToken ct = default
    );

    /// <summary>
    /// Obtiene TODOS los establecimientos del contribuyente (domicilio fiscal 0000 + anexos 0001+).
    /// Lookup independiente del flujo principal — diseñado para poblar <c>LegalEstablishmentCache</c>.
    /// Estrategia: scraping SUNAT primero (ficha principal + getLocAnex), luego API Peru como fallback.
    /// </summary>
    Task<List<EstablishmentLookupResult>> FetchAllEstablishmentsAsync(
        string ruc,
        CancellationToken ct = default
    );

    /// <summary>
    /// Obtiene el domicilio fiscal (código "0000") del contribuyente desde API Peru.
    /// Especialmente útil para RUC 10 — la consulta pública SUNAT oculta la dirección
    /// de personas naturales por protección de datos, pero este endpoint la devuelve.
    /// Retorna null si no hay datos o el plan de API Peru no soporta el endpoint.
    /// </summary>
    Task<EstablishmentLookupResult?> FetchFiscalDomicileAsync(
        string ruc,
        CancellationToken ct = default
    );
}
