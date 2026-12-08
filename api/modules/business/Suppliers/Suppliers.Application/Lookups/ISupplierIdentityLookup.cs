namespace Suppliers.Application.Lookups;

public sealed record SupplierPersonLookup(
    string Dni,
    string FullName,
    string Names,
    string PaternalSurname,
    string MaternalSurname
);

public sealed record SupplierCompanyLookup(string Ruc, string BusinessName);

public interface ISupplierIdentityLookup
{
    Task<SupplierPersonLookup> FindByDniAsync(string dni, CancellationToken ct = default);

    Task<SupplierCompanyLookup> FindByRucAsync(string ruc, CancellationToken ct = default);
}
