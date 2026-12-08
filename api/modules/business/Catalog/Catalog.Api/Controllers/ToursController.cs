using Auth.Api.Authorization;
using Catalog.Application.Tours.Commands;
using Catalog.Application.Tours.Dtos;
using Catalog.Application.Tours.Queries;
using Catalog.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Setup.Domain.Pagination;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("api/tours")]
[Tags("Tours")]
[Authorize]
public sealed class ToursController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Tour", TourResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(PagedResponse<TourResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<TourResponse>>> List(
        [FromQuery] GetToursQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("{tourId:guid}")]
    [AuthorizePermission("Tour", TourResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(TourResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TourResponse>> Get(Guid tourId, CancellationToken ct) =>
        Ok(await sender.Send(new GetTourByIdQuery(tourId), ct));

    [HttpPost]
    [AuthorizePermission("Tour", TourResource.Actions.Create)]
    [ProducesResponseType(typeof(TourResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<TourResponse>> Create(
        [FromBody] CreateTourRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateTourCommand(request.Name, request.Description, request.Days, request.Nights),
            ct
        );
        return Created($"/api/tours/{response.Id}", response);
    }

    [HttpPut("{tourId:guid}")]
    [AuthorizePermission("Tour", TourResource.Actions.Update)]
    [ProducesResponseType(typeof(TourResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TourResponse>> Update(
        Guid tourId,
        [FromBody] UpdateTourRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateTourCommand(
                    tourId,
                    request.Name,
                    request.Description,
                    request.Days,
                    request.Nights
                ),
                ct
            )
        );

    [HttpPost("{tourId:guid}/duplicate")]
    [AuthorizePermission("Tour", TourResource.Actions.Create)]
    [ProducesResponseType(typeof(TourResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<TourResponse>> Duplicate(
        Guid tourId,
        [FromBody] DuplicateTourRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new DuplicateTourCommand(tourId, request.Name, request.Sections),
            ct
        );
        return Created($"/api/tours/{response.Id}", response);
    }

    [HttpDelete("{tourId:guid}")]
    [AuthorizePermission("Tour", TourResource.Actions.Delete)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Delete(Guid tourId, CancellationToken ct)
    {
        await sender.Send(new DeleteTourCommand(tourId), ct);
        return Ok(new MessageResponse("Tour eliminado."));
    }

    [HttpPut("{tourId:guid}/deactivate")]
    [AuthorizePermission("Tour", TourResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Deactivate(Guid tourId, CancellationToken ct)
    {
        await sender.Send(new DeactivateTourCommand(tourId), ct);
        return Ok(new MessageResponse("Tour desactivado."));
    }

    [HttpPut("{tourId:guid}/activate")]
    [AuthorizePermission("Tour", TourResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Activate(Guid tourId, CancellationToken ct)
    {
        await sender.Send(new ActivateTourCommand(tourId), ct);
        return Ok(new MessageResponse("Tour activado."));
    }
}
