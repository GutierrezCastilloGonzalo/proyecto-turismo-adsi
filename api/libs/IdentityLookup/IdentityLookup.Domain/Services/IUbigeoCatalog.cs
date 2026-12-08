using IdentityLookup.Domain.ValueObjects;

namespace IdentityLookup.Domain.Services;

public interface IUbigeoCatalog
{
    IReadOnlyList<UbigeoDepartment> GetDepartments();
    IReadOnlyList<UbigeoProvince> GetProvinces(string departmentCode);
    IReadOnlyList<UbigeoDistrict> GetDistricts(string provinceCode);
    UbigeoResolution Resolve(string ubigeoCode);
    IReadOnlyList<UbigeoSearchResult> Search(string query, int limit = 20);
    UbigeoMatchResult TryMatchByNames(
        string? departmentName,
        string? provinceName = null,
        string? districtName = null
    );
    UbigeoAddressParseResult ParseFiscalAddress(string? fullAddress);
}
