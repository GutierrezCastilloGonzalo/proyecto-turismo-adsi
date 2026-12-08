using IdentityLookup.Application.Features.NaturalPersons;
using IdentityLookup.Application.Features.SunatContributors;

namespace IdentityLookup.Application.Contracts;

/// <summary>
/// Puerto público de la lib. El host y los módulos de negocio no deben usar queries de cache.
/// </summary>
public interface IIdentityLookup
{
    /// <summary>
    /// <paramref name="forceRefresh"/> fuerza re-consulta a RENIEC/API Peru y actualiza el cache
    /// aunque ya exista un hit. Independientemente de este flag, un cache más viejo que el
    /// umbral de staleness de la lib también se refresca automáticamente.
    /// </summary>
    Task<ReniecCacheResponse> FindPersonByDniAsync(
        string dni,
        bool forceRefresh = false,
        CancellationToken ct = default
    );

    /// <summary>
    /// <paramref name="forceRefresh"/> fuerza re-consulta a SUNAT/API Peru y actualiza el cache
    /// aunque ya exista un hit (útil porque Status/Condition pueden cambiar con el tiempo).
    /// Independientemente de este flag, un cache más viejo que el umbral de staleness de la lib
    /// también se refresca automáticamente.
    /// </summary>
    Task<SunatContributorResponse> FindCompanyByRucAsync(
        string ruc,
        bool forceRefresh = false,
        CancellationToken ct = default
    );
}
