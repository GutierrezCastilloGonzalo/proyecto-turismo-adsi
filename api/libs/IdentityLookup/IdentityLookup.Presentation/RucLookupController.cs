using IdentityLookup.Application.Contracts;
using IdentityLookup.Application.Features.SunatContributors;
using IdentityLookup.Domain.Pagination;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace IdentityLookup.Presentation;

[ApiController]
[Authorize]
[Route("api/identity-lookup")]
[Tags("IdentityLookup")]
public class RucLookupController(ISender sender, IIdentityLookup identityLookup) : ControllerBase
{
    [HttpGet("ruc-cache")]
    [ProducesResponseType(typeof(PagedResponse<SunatContributorResponse>), StatusCodes.Status200OK)]
    public Task<PagedResponse<SunatContributorResponse>> GetAll(
        [FromQuery] GetAllSunatContributorsQuery query,
        CancellationToken ct
    ) => sender.Send(query, ct);

    [HttpGet("ruc-cache/{id:guid}")]
    [ProducesResponseType(typeof(SunatContributorResponse), StatusCodes.Status200OK)]
    public Task<SunatContributorResponse> GetById(Guid id, CancellationToken ct) =>
        sender.Send(new GetSunatContributorByIdQuery(id), ct);

    [HttpGet("by-ruc/{ruc}")]
    [ProducesResponseType(typeof(SunatContributorResponse), StatusCodes.Status200OK)]
    public Task<SunatContributorResponse> FindByRuc(
        string ruc,
        [FromQuery] bool forceRefresh,
        CancellationToken ct
    ) => identityLookup.FindCompanyByRucAsync(ruc, forceRefresh, ct);

    [HttpGet("by-ruc/{ruc}/establishments")]
    [ProducesResponseType(typeof(List<SunatEstablishmentSnapshot>), StatusCodes.Status200OK)]
    public Task<List<SunatEstablishmentSnapshot>> FetchEstablishments(
        string ruc,
        [FromQuery] bool forceRefresh,
        CancellationToken ct
    ) => sender.Send(new FetchEstablishmentsByRucQuery(ruc, forceRefresh), ct);
}
