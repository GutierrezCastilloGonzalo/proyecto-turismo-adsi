using Auth.Api.Authorization;
using Catalog.Application.TourDestinations.Commands;
using Catalog.Application.TourDestinations.Dtos;
using Catalog.Application.TourDestinations.Queries;
using Catalog.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

/// <summary>
/// Destinos asociados a un tour. Los permisos son los de Tour: es contenido del tour.
/// </summary>
[ApiController]
[Route("api/tours/{tourId:guid}/destinations")]
[Tags("Destinos del tour")]
[Authorize]
public sealed class TourDestinationsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Tour", TourResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(List<TourDestinationResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TourDestinationResponse>>> List(
        Guid tourId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetTourDestinationsQuery(tourId), ct));

    [HttpPut]
    [AuthorizePermission("Tour", TourResource.Actions.Update)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Set(
        Guid tourId,
        [FromBody] SetTourDestinationsRequest request,
        CancellationToken ct
    )
    {
        await sender.Send(new SetTourDestinationsCommand(tourId, request.DestinationIds), ct);
        return Ok(new MessageResponse("Destinos del tour actualizados."));
    }
}
