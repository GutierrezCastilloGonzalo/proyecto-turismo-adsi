namespace IdentityLookup.Domain.Services;

public record DniLookupResult(
    string Dni,
    string Names,
    string PaternalSurname,
    string MaternalSurname,
    string FullName
);

public interface IDniLookupService
{
    /// <summary>
    /// Obtiene los datos de una persona por DNI.
    /// Intenta con API Peru primero, luego scraping de eldni.com como fallback.
    /// Retorna null si no puede resolverlo.
    /// </summary>
    Task<DniLookupResult?> FetchNameByDniAsync(string dni, CancellationToken ct = default);
}
