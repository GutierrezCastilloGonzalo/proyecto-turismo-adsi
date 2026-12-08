using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Suppliers.Application.ItineraryCosts.Commands;
using Suppliers.Application.ItineraryCosts.Dtos;
using Suppliers.Application.ItineraryCosts.Queries;
using Suppliers.Domain.Authorization.Resources;

namespace Suppliers.Api.Controllers;

[ApiController]
[Route("api/itinerary-costs")]
[Tags("ItineraryCosts")]
[Authorize]
public sealed class ItineraryCostsController(ISender sender) : ControllerBase
{
    [HttpGet("{itineraryCostId:guid}")]
    [AuthorizePermission("ItineraryCost", ItineraryCostResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(ItineraryCostResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ItineraryCostResponse>> Get(
        Guid itineraryCostId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetItineraryCostByIdQuery(itineraryCostId), ct));

    [HttpPut("{itineraryCostId:guid}")]
    [AuthorizePermission("ItineraryCost", ItineraryCostResource.Actions.Update)]
    [ProducesResponseType(typeof(ItineraryCostResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ItineraryCostResponse>> Update(
        Guid itineraryCostId,
        [FromBody] UpdateItineraryCostRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateItineraryCostCommand(
                    itineraryCostId,
                    request.ServiceId,
                    request.SupplierId,
                    request.BillingUnit,
                    request.Quantity,
                    request.UnitPrice,
                    request.CurrencyId
                ),
                ct
            )
        );

    [HttpDelete("{itineraryCostId:guid}")]
    [AuthorizePermission("ItineraryCost", ItineraryCostResource.Actions.Delete)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Delete(
        Guid itineraryCostId,
        CancellationToken ct
    )
    {
        await sender.Send(new DeleteItineraryCostCommand(itineraryCostId), ct);
        return Ok(new MessageResponse("Costo de itinerario eliminado."));
    }

    [HttpPost("{itineraryCostId:guid}/activate")]
    [AuthorizePermission("ItineraryCost", ItineraryCostResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Activate(
        Guid itineraryCostId,
        CancellationToken ct
    )
    {
        await sender.Send(new ActivateItineraryCostCommand(itineraryCostId), ct);
        return Ok(new MessageResponse("Costo de itinerario activado."));
    }

    [HttpPost("{itineraryCostId:guid}/deactivate")]
    [AuthorizePermission("ItineraryCost", ItineraryCostResource.Actions.Archive)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Deactivate(
        Guid itineraryCostId,
        CancellationToken ct
    )
    {
        await sender.Send(new DeactivateItineraryCostCommand(itineraryCostId), ct);
        return Ok(new MessageResponse("Costo de itinerario desactivado."));
    }
}
