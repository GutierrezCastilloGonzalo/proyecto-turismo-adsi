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

[ApiController]
[Route("api/tours/{tourId:guid}/variants")]
[Tags("TourVariants")]
[Authorize]
public sealed class TourVariantsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("TourTariff", TourTariffResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(IReadOnlyList<TourVariantResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TourVariantResponse>>> List(
        Guid tourId,
        CancellationToken ct
    ) => Ok(await sender.Send(new ListTourVariantsQuery(tourId), ct));

    /// <summary>
    /// Materializa la combinación. Normalmente no hace falta —la variante nace sola al vender—;
    /// se usa para poder configurarle tramos por volumen antes de la primera venta.
    /// </summary>
    [HttpPost]
    [AuthorizePermission("TourTariff", TourTariffResource.Actions.Create)]
    [ProducesResponseType(typeof(TourVariantResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<TourVariantResponse>> Create(
        Guid tourId,
        [FromBody] CreateTourVariantRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateTourVariantCommand(tourId, request.TourAttributeValueIds),
            ct
        );
        return Created($"/api/tours/{tourId}/variants/{response.Id}", response);
    }

    /// <summary>Cotiza sin materializar la variante.</summary>
    [HttpPost("quote")]
    [AuthorizePermission("TourTariff", TourTariffResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(CalculatedVariantPriceResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<CalculatedVariantPriceResponse>> Quote(
        Guid tourId,
        [FromBody] CalculateVariantPriceRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new CalculateVariantPriceQuery(
                    tourId,
                    request.TourAttributeValueIds,
                    request.PaxCount,
                    request.GroupPaxCount
                ),
                ct
            )
        );

    [HttpPost("{variantId:guid}/tiers")]
    [AuthorizePermission("TourTariff", TourTariffResource.Actions.Create)]
    [ProducesResponseType(typeof(VariantPriceTierResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<VariantPriceTierResponse>> CreateTier(
        Guid tourId,
        Guid variantId,
        [FromBody] CreateVariantPriceTierRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateVariantPriceTierCommand(
                variantId,
                request.MinPax,
                request.MaxPax,
                request.PricePerPax
            ),
            ct
        );
        return Created($"/api/tours/{tourId}/variants/{variantId}/tiers/{response.Id}", response);
    }

    [HttpPut("{variantId:guid}/tiers/{tierId:guid}")]
    [AuthorizePermission("TourTariff", TourTariffResource.Actions.Update)]
    [ProducesResponseType(typeof(VariantPriceTierResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<VariantPriceTierResponse>> UpdateTier(
        Guid tierId,
        [FromBody] UpdateVariantPriceTierRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateVariantPriceTierCommand(
                    tierId,
                    request.MinPax,
                    request.MaxPax,
                    request.PricePerPax
                ),
                ct
            )
        );

    [HttpDelete("{variantId:guid}/tiers/{tierId:guid}")]
    [AuthorizePermission("TourTariff", TourTariffResource.Actions.Archive)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveTier(Guid tierId, CancellationToken ct)
    {
        await sender.Send(new RemoveVariantPriceTierCommand(tierId), ct);
        return NoContent();
    }
}
