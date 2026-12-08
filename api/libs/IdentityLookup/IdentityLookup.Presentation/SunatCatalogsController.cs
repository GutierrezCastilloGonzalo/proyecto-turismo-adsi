using IdentityLookup.Domain.ValueObjects;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace IdentityLookup.Presentation;

[ApiController]
[Authorize]
[Route("api/identity-lookup/catalogs")]
[Tags("IdentityLookup")]
public class IdentityLookupCatalogsController : ControllerBase
{
    [HttpGet("contributor-types")]
    public IReadOnlyCollection<ContributorTypeInfo> GetContributorTypes() =>
        ContributorTypeInfo.All;

    [HttpGet("contributor-statuses")]
    public IReadOnlyCollection<ContributorStatusInfo> GetContributorStatuses() =>
        ContributorStatusInfo.All;

    [HttpGet("contributor-conditions")]
    public IReadOnlyCollection<ContributorConditionInfo> GetContributorConditions() =>
        ContributorConditionInfo.All;

    [HttpGet("accounting-systems")]
    public IReadOnlyCollection<AccountingSystemInfo> GetAccountingSystems() =>
        AccountingSystemInfo.All;

    [HttpGet("cpe-emission-systems")]
    public IReadOnlyCollection<CpeEmissionSystemInfo> GetCpeEmissionSystems() =>
        CpeEmissionSystemInfo.All;

    [HttpGet("contributor-categories")]
    public IReadOnlyCollection<ContributorCategoryInfo> GetContributorCategories() =>
        ContributorCategoryInfo.All;

    [HttpGet("ruc-kinds")]
    public IReadOnlyCollection<RucKindInfo> GetRucKinds() => RucKindInfo.All;

    [HttpGet("establishment-categories")]
    public IReadOnlyCollection<EstablishmentCategoryInfo> GetEstablishmentCategories() =>
        EstablishmentCategoryInfo.All;

    [HttpGet("establishment-types")]
    public IReadOnlyCollection<EstablishmentTypeInfo> GetEstablishmentTypes() =>
        EstablishmentTypeInfo.All;
}
