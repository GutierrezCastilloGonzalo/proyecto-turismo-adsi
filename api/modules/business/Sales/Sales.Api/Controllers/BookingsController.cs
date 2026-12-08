using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pricing.Application.ExchangeRates.Sync.Dtos.Responses;
using Sales.Application.BookingItems.Commands;
using Sales.Application.BookingItems.Dtos;
using Sales.Application.Bookings.Commands;
using Sales.Application.Bookings.Dtos;
using Sales.Application.Bookings.Itineraries.Commands;
using Sales.Application.Bookings.Queries;
using Sales.Application.ReversalReasons.Dtos;
using Sales.Application.ReversalReasons.Queries;
using Sales.Domain.Authorization.Resources;
using Setup.Domain.Pagination;

namespace Sales.Api.Controllers;

[ApiController]
[Route("api/bookings")]
[Tags("Bookings")]
[Authorize]
public sealed class BookingsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Booking", BookingResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(PagedResponse<BookingResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<BookingResponse>>> List(
        [FromQuery] GetBookingsQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("{id:guid}")]
    [AuthorizePermission("Booking", BookingResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingResponse>> Get(Guid id, CancellationToken ct) =>
        Ok(await sender.Send(new GetBookingByIdQuery(id), ct));

    [HttpGet("{id:guid}/itinerary-pdf")]
    [AuthorizePermission("Booking", BookingResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> DownloadItineraryPdf(
        Guid id,
        [FromQuery] string? locale,
        CancellationToken ct
    )
    {
        var document = await sender.Send(new ExportBookingItineraryPdfQuery(id, locale), ct);
        Response.Headers.Append("Access-Control-Expose-Headers", "Content-Disposition");
        Response.Headers.Append("Cache-Control", "no-cache, no-store, must-revalidate");
        Response.Headers.Append("Pragma", "no-cache");
        Response.Headers.Append("Expires", "0");
        return File(document.Content, document.ContentType, document.FileName);
    }

    [HttpPost]
    [AuthorizePermission("Booking", BookingResource.Actions.Create)]
    [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<BookingResponse>> Create(
        [FromBody] CreateBookingRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateBookingCommand(
                request.CustomerId,
                request.NewCustomer,
                request.SellerId,
                request.LanguageId,
                request.CurrencyId,
                request.PaxCount,
                request.Name,
                request.TravelDate
            ),
            ct
        );
        return Created($"/api/bookings/{response.Id}", response);
    }

    [HttpPut("{id:guid}")]
    [AuthorizePermission("Booking", BookingResource.Actions.Update)]
    [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingResponse>> Update(
        Guid id,
        [FromBody] UpdateBookingRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                // request.SellerId se ignora a propósito: el vendedor no se reasigna.
                new UpdateBookingCommand(
                    id,
                    request.CustomerId,
                    request.NewCustomer,
                    request.LanguageId,
                    request.CurrencyId,
                    request.PaxCount,
                    request.Name,
                    request.TravelDate
                ),
                ct
            )
        );

    [HttpPost("{id:guid}/confirm")]
    [AuthorizePermission("Booking", BookingResource.Actions.ChangeStatus)]
    [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingResponse>> Confirm(Guid id, CancellationToken ct) =>
        Ok(await sender.Send(new ConfirmBookingCommand(id), ct));

    [HttpPost("{id:guid}/cancel")]
    [AuthorizePermission("Booking", BookingResource.Actions.ChangeStatus)]
    [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingResponse>> Cancel(Guid id, CancellationToken ct) =>
        Ok(await sender.Send(new CancelBookingCommand(id), ct));

    [HttpPost("{id:guid}/reverse")]
    [AuthorizePermission("Booking", BookingResource.Actions.ReverseStatus)]
    [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingResponse>> Reverse(
        Guid id,
        [FromBody] ReverseBookingRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new ReverseBookingConfirmationCommand(
                    id,
                    request.ReasonId,
                    request.Detail,
                    request.ExpectedCode
                ),
                ct
            )
        );

    [HttpPost("{id:guid}/revive")]
    [AuthorizePermission("Booking", BookingResource.Actions.ReverseStatus)]
    [ProducesResponseType(typeof(BookingResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingResponse>> Revive(
        Guid id,
        [FromBody] ReverseBookingRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new ReviveBookingCommand(
                    id,
                    request.ReasonId,
                    request.Detail,
                    request.ExpectedCode
                ),
                ct
            )
        );

    [HttpGet("{id:guid}/transitions")]
    [AuthorizePermission("Booking", BookingResource.Actions.ViewResource)]
    [ProducesResponseType(
        typeof(IReadOnlyList<BookingStatusTransitionResponse>),
        StatusCodes.Status200OK
    )]
    public async Task<ActionResult<IReadOnlyList<BookingStatusTransitionResponse>>> Transitions(
        Guid id,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetBookingTransitionsQuery(id), ct));

    [HttpPost("{id:guid}/items")]
    [AuthorizePermission("BookingItem", BookingItemResource.Actions.Create)]
    [ProducesResponseType(typeof(BookingItemResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<BookingItemResponse>> AddItem(
        Guid id,
        [FromBody] AddBookingItemRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new AddBookingItemCommand(
                id,
                request.TourId,
                request.TourAttributeValueIds,
                request.OptionalValueIds,
                request.Quantity
            ),
            ct
        );
        return Created($"/api/bookings/{id}/items/{response.Id}", response);
    }

    [HttpPut("{id:guid}/items/{itemId:guid}")]
    [AuthorizePermission("BookingItem", BookingItemResource.Actions.Update)]
    [ProducesResponseType(typeof(BookingItemResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingItemResponse>> UpdateItem(
        Guid id,
        Guid itemId,
        [FromBody] UpdateBookingItemRequest request,
        CancellationToken ct
    ) => Ok(await sender.Send(new UpdateBookingItemCommand(id, itemId, request.Quantity), ct));

    [HttpPut("{id:guid}/items/{itemId:guid}/texts")]
    [AuthorizePermission("BookingItem", BookingItemResource.Actions.Update)]
    [ProducesResponseType(typeof(BookingItemResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingItemResponse>> UpdateItemTexts(
        Guid id,
        Guid itemId,
        [FromBody] UpdateBookingItemTextsRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateBookingItemTextsCommand(
                    id,
                    itemId,
                    request.TourName,
                    request.VariantLabel,
                    request
                        .OptionalLabels?.Select(o => new OptionalLabelInput(
                            o.TourAttributeValueId,
                            o.Label
                        ))
                        .ToList()
                ),
                ct
            )
        );

    [HttpPut("{id:guid}/items/{itemId:guid}/customization")]
    [AuthorizePermission("Booking", BookingResource.Actions.Update)]
    [ProducesResponseType(typeof(BookingItemResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingItemResponse>> UpdateItemCustomization(
        Guid id,
        Guid itemId,
        [FromBody] UpdateBookingItemCustomizationRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateBookingItemCustomizationCommand(id, itemId, request.Note, request.Clear),
                ct
            )
        );

    [HttpDelete("{id:guid}/items/{itemId:guid}")]
    [AuthorizePermission("BookingItem", BookingItemResource.Actions.Delete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteItem(Guid id, Guid itemId, CancellationToken ct)
    {
        await sender.Send(new DeleteBookingItemCommand(id, itemId), ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}/items/{itemId:guid}/costs")]
    [AuthorizePermission("BookingItem", BookingItemResource.Actions.Delete)]
    [ProducesResponseType(typeof(BookingItemResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingItemResponse>> RemoveItemCosts(
        Guid id,
        Guid itemId,
        [FromBody] RemoveBookingItemCostsRequest request,
        [FromQuery] bool recalculate = true,
        CancellationToken ct = default
    ) =>
        Ok(
            await sender.Send(
                new RemoveBookingItemCostsCommand(id, itemId, request.CostIds, recalculate),
                ct
            )
        );

    /// <summary>Vuelve a copiar los días de la plantilla del tour de esa línea (van al final).</summary>
    [HttpPost("{id:guid}/items/{itemId:guid}/itineraries/reset")]
    [AuthorizePermission("Booking", BookingResource.Actions.Update)]
    [ProducesResponseType(
        typeof(Sales.Application.Bookings.Dtos.MessageResponse),
        StatusCodes.Status200OK
    )]
    public async Task<
        ActionResult<Sales.Application.Bookings.Dtos.MessageResponse>
    > ResetItemItineraries(Guid id, Guid itemId, CancellationToken ct) =>
        Ok(await sender.Send(new ResetBookingItemItinerariesCommand(id, itemId), ct));

    [HttpPost("{id:guid}/exchange-rates/sync/preview")]
    [AuthorizePermission("Booking", BookingResource.Actions.Update)]
    [ProducesResponseType(typeof(ExchangeRateSyncPreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExchangeRateSyncPreviewResponse>> PreviewExchangeRateSync(
        Guid id,
        [FromQuery] string baseCurrencyCode,
        [FromQuery] string targetCurrencyCode,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new PreviewBookingExchangeRateSyncCommand(id, baseCurrencyCode, targetCurrencyCode),
                ct
            )
        );

    [HttpPost("{id:guid}/exchange-rates/sync")]
    [AuthorizePermission("Booking", BookingResource.Actions.Update)]
    [ProducesResponseType(typeof(ExchangeRateSyncPreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExchangeRateSyncPreviewResponse>> ApplyExchangeRateSync(
        Guid id,
        [FromBody] ApplyBookingExchangeRateSyncRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new ApplyBookingExchangeRateSyncCommand(
                    id,
                    request.BaseCurrencyCode,
                    request.TargetCurrencyCode,
                    request.Date,
                    request.ExpectedFingerprint
                ),
                ct
            )
        );
}

public sealed record ApplyBookingExchangeRateSyncRequest(
    string BaseCurrencyCode,
    string TargetCurrencyCode,
    DateOnly Date,
    string ExpectedFingerprint
);
