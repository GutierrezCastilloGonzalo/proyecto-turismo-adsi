using Auth.Api.Authorization;
using Catalog.Application.Destinations.Commands;
using Catalog.Application.Destinations.Dtos;
using Catalog.Application.Destinations.Queries;
using Catalog.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Setup.Domain.Pagination;

namespace Catalog.Api.Controllers;

[ApiController]
[Route("api/destinations")]
[Tags("Destinations")]
[Authorize]
public sealed class DestinationsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Destination", DestinationResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(PagedResponse<DestinationResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<DestinationResponse>>> List(
        [FromQuery] GetDestinationsQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("{destinationId:guid}")]
    [AuthorizePermission("Destination", DestinationResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(DestinationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DestinationResponse>> Get(
        Guid destinationId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetDestinationByIdQuery(destinationId), ct));

    [HttpPost]
    [AuthorizePermission("Destination", DestinationResource.Actions.Create)]
    [ProducesResponseType(typeof(DestinationResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<DestinationResponse>> Create(
        [FromBody] CreateDestinationRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(new CreateDestinationCommand(request.Name), ct);
        return Created($"/api/destinations/{response.Id}", response);
    }

    [HttpPut("{destinationId:guid}")]
    [AuthorizePermission("Destination", DestinationResource.Actions.Update)]
    [ProducesResponseType(typeof(DestinationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DestinationResponse>> Update(
        Guid destinationId,
        [FromBody] UpdateDestinationRequest request,
        CancellationToken ct
    ) => Ok(await sender.Send(new UpdateDestinationCommand(destinationId, request.Name), ct));

    [HttpDelete("{destinationId:guid}")]
    [AuthorizePermission("Destination", DestinationResource.Actions.Delete)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Delete(
        Guid destinationId,
        CancellationToken ct
    )
    {
        await sender.Send(new DeleteDestinationCommand(destinationId), ct);
        return Ok(new MessageResponse("Destino eliminado."));
    }

    [HttpPut("{destinationId:guid}/deactivate")]
    [AuthorizePermission("Destination", DestinationResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Deactivate(
        Guid destinationId,
        CancellationToken ct
    )
    {
        await sender.Send(new DeactivateDestinationCommand(destinationId), ct);
        return Ok(new MessageResponse("Destino desactivado."));
    }

    [HttpPut("{destinationId:guid}/activate")]
    [AuthorizePermission("Destination", DestinationResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Activate(
        Guid destinationId,
        CancellationToken ct
    )
    {
        await sender.Send(new ActivateDestinationCommand(destinationId), ct);
        return Ok(new MessageResponse("Destino activado."));
    }
}
