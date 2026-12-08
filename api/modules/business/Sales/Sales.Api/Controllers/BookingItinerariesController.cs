using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sales.Application.Bookings.Dtos;
using Sales.Application.Bookings.Itineraries.Commands;
using Sales.Application.Bookings.Itineraries.Dtos;
using Sales.Application.Bookings.Itineraries.Queries;
using Sales.Domain.Authorization.Resources;

namespace Sales.Api.Controllers;

/// <summary>
/// Itinerario del paquete: días copiados de los tours cotizados y editables en cotización. Es
/// parte de la venta, así que va con los permisos de Booking y no con un recurso propio.
/// </summary>
[ApiController]
[Route("api/bookings/{bookingId:guid}/itineraries")]
[Tags("Bookings")]
[Authorize]
public sealed class BookingItinerariesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Booking", BookingResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(IReadOnlyList<BookingItineraryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BookingItineraryResponse>>> List(
        Guid bookingId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetBookingItinerariesQuery(bookingId), ct));

    [HttpPost]
    [AuthorizePermission("Booking", BookingResource.Actions.Update)]
    [ProducesResponseType(typeof(BookingItineraryResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<BookingItineraryResponse>> Create(
        Guid bookingId,
        [FromBody] CreateBookingItineraryRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateBookingItineraryCommand(bookingId, request.Title, request.Description),
            ct
        );
        return Created($"/api/bookings/{bookingId}/itineraries/{response.Id}", response);
    }

    [HttpPut("order")]
    [AuthorizePermission("Booking", BookingResource.Actions.Update)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Reorder(
        Guid bookingId,
        [FromBody] ReorderBookingItinerariesRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new ReorderBookingItinerariesCommand(bookingId, request.OrderedIds),
                ct
            )
        );

    [HttpPut("{dayId:guid}")]
    [AuthorizePermission("Booking", BookingResource.Actions.Update)]
    [ProducesResponseType(typeof(BookingItineraryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingItineraryResponse>> Update(
        Guid bookingId,
        Guid dayId,
        [FromBody] UpdateBookingItineraryRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateBookingItineraryCommand(
                    bookingId,
                    dayId,
                    request.Title,
                    request.Description
                ),
                ct
            )
        );

    [HttpDelete("{dayId:guid}")]
    [AuthorizePermission("Booking", BookingResource.Actions.Update)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Delete(
        Guid bookingId,
        Guid dayId,
        CancellationToken ct
    ) => Ok(await sender.Send(new DeleteBookingItineraryCommand(bookingId, dayId), ct));

    [HttpPost("{dayId:guid}/costs")]
    [AuthorizePermission("Booking", BookingResource.Actions.Update)]
    [ProducesResponseType(typeof(BookingItineraryCostResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<BookingItineraryCostResponse>> CreateCost(
        Guid bookingId,
        Guid dayId,
        [FromBody] CreateBookingItineraryCostRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateBookingItineraryCostCommand(
                bookingId,
                dayId,
                request.ServiceId,
                request.SupplierId,
                request.BillingUnit,
                request.Quantity,
                request.UnitPrice,
                request.CurrencyId
            ),
            ct
        );
        return Created(
            $"/api/bookings/{bookingId}/itineraries/{dayId}/costs/{response.Id}",
            response
        );
    }

    [HttpPut("{dayId:guid}/costs/{costId:guid}")]
    [AuthorizePermission("Booking", BookingResource.Actions.Update)]
    [ProducesResponseType(typeof(BookingItineraryCostResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingItineraryCostResponse>> UpdateCost(
        Guid bookingId,
        Guid dayId,
        Guid costId,
        [FromBody] UpdateBookingItineraryCostRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateBookingItineraryCostCommand(
                    bookingId,
                    dayId,
                    costId,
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

    [HttpDelete("{dayId:guid}/costs/{costId:guid}")]
    [AuthorizePermission("Booking", BookingResource.Actions.Update)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> DeleteCost(
        Guid bookingId,
        Guid dayId,
        Guid costId,
        CancellationToken ct
    ) => Ok(await sender.Send(new DeleteBookingItineraryCostCommand(bookingId, dayId, costId), ct));
}
