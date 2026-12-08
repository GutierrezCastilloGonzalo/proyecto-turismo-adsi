using Auth.Api.Authorization;
using Catalog.Application.TourServices.Commands;
using Catalog.Application.TourServices.Dtos;
using Catalog.Application.TourServices.Queries;
using Catalog.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

/// <summary>
/// Inclusiones y exclusiones de un tour. Los permisos son los de Tour: es contenido del tour,
/// igual que los itinerarios, y no un recurso propio.
/// </summary>
[ApiController]
[Route("api/tours/{tourId:guid}/services")]
[Tags("Servicios del tour")]
[Authorize]
public sealed class TourServicesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Tour", TourResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(List<TourServiceResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TourServiceResponse>>> List(
        Guid tourId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetTourServicesQuery(tourId), ct));

    [HttpPut]
    [AuthorizePermission("Tour", TourResource.Actions.Update)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Set(
        Guid tourId,
        [FromBody] SetTourServicesRequest request,
        CancellationToken ct
    )
    {
        await sender.Send(
            new SetTourServicesCommand(
                tourId,
                (request.Services ?? [])
                    .Select(s => new TourServiceLink(
                        s.ServiceId,
                        s.IsIncluded,
                        s.SortOrder,
                        s.IsOptional
                    ))
                    .ToList()
            ),
            ct
        );
        return Ok(new MessageResponse("Servicios del tour actualizados."));
    }
}
