using IdentityLookup.Application.Contracts;
using IdentityLookup.Application.Features.NaturalPersons;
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
public class DniLookupController(ISender sender, IIdentityLookup identityLookup) : ControllerBase
{
    [HttpGet("dni-cache")]
    [ProducesResponseType(typeof(PagedResponse<ReniecCacheResponse>), StatusCodes.Status200OK)]
    public Task<PagedResponse<ReniecCacheResponse>> GetAll(
        [FromQuery] GetAllNaturalPersonsQuery query,
        CancellationToken ct
    ) => sender.Send(query, ct);

    [HttpGet("dni-cache/{id:guid}")]
    [ProducesResponseType(typeof(ReniecCacheResponse), StatusCodes.Status200OK)]
    public Task<ReniecCacheResponse> GetById(Guid id, CancellationToken ct) =>
        sender.Send(new GetNaturalPersonByIdQuery(id), ct);

    [HttpGet("by-dni/{dni}")]
    [ProducesResponseType(typeof(ReniecCacheResponse), StatusCodes.Status200OK)]
    public Task<ReniecCacheResponse> FindByDni(
        string dni,
        [FromQuery] bool forceRefresh,
        CancellationToken ct
    ) => identityLookup.FindPersonByDniAsync(dni, forceRefresh, ct);
}
