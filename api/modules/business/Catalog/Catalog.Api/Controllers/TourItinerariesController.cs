using Auth.Api.Authorization;
using Catalog.Application.Itineraries.Commands;
using Catalog.Application.Itineraries.Dtos;
using Catalog.Application.Itineraries.Queries;
using Catalog.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Api.Controllers;

/// <summary>
/// Los días de un tour. Colección hija: el tourId viaja en la ruta y nunca en el body, y los
/// permisos son los de Tour — quien edita un tour edita sus días.
/// </summary>
[ApiController]
[Route("api/tours/{tourId:guid}/itineraries")]
[Tags("Itinerarios")]
[Authorize]
public sealed class TourItinerariesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Tour", TourResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(List<ItineraryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ItineraryResponse>>> List(
        Guid tourId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetItinerariesByTourQuery(tourId), ct));

    [HttpGet("{itineraryId:guid}")]
    [AuthorizePermission("Tour", TourResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(ItineraryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ItineraryResponse>> Get(
        Guid tourId,
        Guid itineraryId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetItineraryByIdQuery(tourId, itineraryId), ct));

    [HttpGet("guide-pdf")]
    [AuthorizePermission("Tour", TourResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> DownloadGuidePdf(
        Guid tourId,
        [FromQuery] string? locale,
        CancellationToken ct
    )
    {
        var document = await sender.Send(new ExportTourGuidePdfQuery(tourId, locale), ct);
        Response.Headers.Append("Access-Control-Expose-Headers", "Content-Disposition");
        Response.Headers.Append("Cache-Control", "no-cache, no-store, must-revalidate");
        Response.Headers.Append("Pragma", "no-cache");
        Response.Headers.Append("Expires", "0");
        return File(document.Content, document.ContentType, document.FileName);
    }

    [HttpPost]
    [AuthorizePermission("Tour", TourResource.Actions.Create)]
    [ProducesResponseType(typeof(ItineraryResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<ItineraryResponse>> Create(
        Guid tourId,
        [FromBody] CreateItineraryRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateItineraryCommand(
                tourId,
                request.DayNumber,
                request.Title,
                request.Description
            ),
            ct
        );
        return Created($"/api/tours/{tourId}/itineraries/{response.Id}", response);
    }

    [HttpPut("{itineraryId:guid}")]
    [AuthorizePermission("Tour", TourResource.Actions.Update)]
    [ProducesResponseType(typeof(ItineraryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ItineraryResponse>> Update(
        Guid tourId,
        Guid itineraryId,
        [FromBody] UpdateItineraryRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateItineraryCommand(
                    tourId,
                    itineraryId,
                    request.DayNumber,
                    request.Title,
                    request.Description
                ),
                ct
            )
        );

    [HttpDelete("{itineraryId:guid}")]
    [AuthorizePermission("Tour", TourResource.Actions.Delete)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Delete(
        Guid tourId,
        Guid itineraryId,
        CancellationToken ct
    )
    {
        await sender.Send(new DeleteItineraryCommand(tourId, itineraryId), ct);
        return Ok(new MessageResponse("Itinerario eliminado."));
    }
}
