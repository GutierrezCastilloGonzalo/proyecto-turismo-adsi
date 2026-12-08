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
[Route("api/itineraries/{itineraryId:guid}/itinerary-costs")]
[Tags("ItineraryCosts")]
[Authorize]
public sealed class ItineraryDayCostsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("ItineraryCost", ItineraryCostResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(IReadOnlyList<ItineraryCostResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ItineraryCostResponse>>> List(
        Guid itineraryId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetItineraryCostsByItineraryQuery(itineraryId), ct));

    [HttpPost]
    [AuthorizePermission("ItineraryCost", ItineraryCostResource.Actions.Create)]
    [ProducesResponseType(typeof(ItineraryCostResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<ItineraryCostResponse>> Create(
        Guid itineraryId,
        [FromBody] CreateItineraryCostRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateItineraryCostCommand(
                itineraryId,
                request.ServiceId,
                request.SupplierId,
                request.BillingUnit,
                request.Quantity,
                request.UnitPrice,
                request.CurrencyId
            ),
            ct
        );
        return Created($"/api/itinerary-costs/{response.Id}", response);
    }
}
