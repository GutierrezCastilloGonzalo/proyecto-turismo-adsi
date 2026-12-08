using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pricing.Application.Variants.Commands;
using Pricing.Application.Variants.Dtos;
using Pricing.Application.Variants.Queries;
using Pricing.Domain.Authorization.Resources;

namespace Pricing.Api.Controllers;

/// <summary>Por qué ejes varía un tour y qué valores tiene habilitados, con su extra por pasajero.</summary>
[ApiController]
[Route("api/tours/{tourId:guid}/attribute-lines")]
[Tags("TourAttributeLines")]
[Authorize]
public sealed class TourAttributeLinesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("TourTariff", TourTariffResource.Actions.ViewResource)]
    [ProducesResponseType(
        typeof(IReadOnlyList<TourAttributeLineResponse>),
        StatusCodes.Status200OK
    )]
    public async Task<ActionResult<IReadOnlyList<TourAttributeLineResponse>>> List(
        Guid tourId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetTourVariantConfigurationQuery(tourId), ct));

    [HttpPost]
    [AuthorizePermission("TourTariff", TourTariffResource.Actions.Create)]
    [ProducesResponseType(typeof(TourAttributeLineResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<TourAttributeLineResponse>> Add(
        Guid tourId,
        [FromBody] AddTourAttributeLineRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new AddTourAttributeLineCommand(
                tourId,
                request.VariantAttributeId,
                request.CreationMode,
                request.SortOrder
            ),
            ct
        );
        return Created($"/api/tours/{tourId}/attribute-lines/{response.Id}", response);
    }

    [HttpPut("{lineId:guid}")]
    [AuthorizePermission("TourTariff", TourTariffResource.Actions.Update)]
    [ProducesResponseType(typeof(TourAttributeLineResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TourAttributeLineResponse>> Update(
        Guid lineId,
        [FromBody] UpdateTourAttributeLineRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateTourAttributeLineCommand(lineId, request.CreationMode, request.SortOrder),
                ct
            )
        );

    [HttpDelete("{lineId:guid}")]
    [AuthorizePermission("TourTariff", TourTariffResource.Actions.Archive)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Remove(Guid lineId, CancellationToken ct)
    {
        await sender.Send(new RemoveTourAttributeLineCommand(lineId), ct);
        return NoContent();
    }

    [HttpPost("{lineId:guid}/values")]
    [AuthorizePermission("TourTariff", TourTariffResource.Actions.Create)]
    [ProducesResponseType(typeof(TourAttributeValueResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<TourAttributeValueResponse>> EnableValue(
        Guid tourId,
        Guid lineId,
        [FromBody] EnableTourAttributeValueRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new EnableTourAttributeValueCommand(
                lineId,
                request.VariantAttributeValueId,
                request.PriceExtra
            ),
            ct
        );
        return Created(
            $"/api/tours/{tourId}/attribute-lines/{lineId}/values/{response.Id}",
            response
        );
    }

    [HttpPut("{lineId:guid}/values/{valueId:guid}/price")]
    [AuthorizePermission("TourTariff", TourTariffResource.Actions.Update)]
    [ProducesResponseType(typeof(TourAttributeValueResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TourAttributeValueResponse>> UpdateValuePrice(
        Guid valueId,
        [FromBody] UpdateTourAttributeValuePriceRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateTourAttributeValuePriceCommand(valueId, request.PriceExtra),
                ct
            )
        );

    [HttpDelete("{lineId:guid}/values/{valueId:guid}")]
    [AuthorizePermission("TourTariff", TourTariffResource.Actions.Archive)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DisableValue(Guid valueId, CancellationToken ct)
    {
        await sender.Send(new DisableTourAttributeValueCommand(valueId), ct);
        return NoContent();
    }
}
