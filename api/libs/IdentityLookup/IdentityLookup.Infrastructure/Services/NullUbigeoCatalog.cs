using IdentityLookup.Domain.Services;
using IdentityLookup.Domain.ValueObjects;

namespace IdentityLookup.Infrastructure.Services;

/// <summary>Stub: Tourism Hub aún no tiene catálogo de ubigeo. Conserva el texto de domicilio.</summary>
public sealed class NullUbigeoCatalog : IUbigeoCatalog
{
    public IReadOnlyList<UbigeoDepartment> GetDepartments() => [];

    public IReadOnlyList<UbigeoProvince> GetProvinces(string departmentCode) => [];

    public IReadOnlyList<UbigeoDistrict> GetDistricts(string provinceCode) => [];

    public UbigeoResolution Resolve(string ubigeoCode) => new(null, null, null);

    public IReadOnlyList<UbigeoSearchResult> Search(string query, int limit = 20) => [];

    public UbigeoMatchResult TryMatchByNames(
        string? departmentName,
        string? provinceName = null,
        string? districtName = null
    ) => new(null, null, null, departmentName, provinceName, districtName);

    public UbigeoAddressParseResult ParseFiscalAddress(string? fullAddress) =>
        new(fullAddress, new UbigeoMatchResult(null, null, null, null, null, null));
}
