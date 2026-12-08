namespace IdentityLookup.Domain.ValueObjects;

public record UbigeoDepartment(string Code, string Name, string Label);

public record UbigeoProvince(string Code, string Name, string Label, string DepartmentCode);

public record UbigeoDistrict(
    string Code,
    string Name,
    string Label,
    string DepartmentCode,
    string ProvinceCode
);

public record UbigeoResolution(
    UbigeoDepartment? Department,
    UbigeoProvince? Province,
    UbigeoDistrict? District
);

public record UbigeoSearchResult(string Code, string Name, string Label, int Level);

public record UbigeoMatchResult(
    UbigeoDepartment? Department,
    UbigeoProvince? Province,
    UbigeoDistrict? District,
    string? DepartmentNameRaw,
    string? ProvinceNameRaw,
    string? DistrictNameRaw
)
{
    public string? UbigeoCode => District?.Code ?? Province?.Code ?? Department?.Code;

    public bool IsFullMatch => District is not null;
}

public record UbigeoAddressParseResult(string? AddressLine, UbigeoMatchResult Match);
