using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sales.Application.Bookings.Dtos;
using Sales.Application.Bookings.Services.Commands;
using Sales.Application.Bookings.Services.Dtos;
using Sales.Application.Bookings.Services.Queries;
using Sales.Domain.Authorization.Resources;

namespace Sales.Api.Controllers;

[ApiController]
[Route("api/bookings/{bookingId:guid}/services")]
[Tags("Bookings")]
[Authorize]
public sealed class BookingServicesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Booking", BookingResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(IReadOnlyList<BookingServiceResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BookingServiceResponse>>> List(
        Guid bookingId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetBookingServicesQuery(bookingId), ct));

    [HttpPost]
    [AuthorizePermission("Booking", BookingResource.Actions.Update)]
    [ProducesResponseType(typeof(BookingServiceResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<BookingServiceResponse>> Create(
        Guid bookingId,
        [FromBody] CreateBookingServiceRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateBookingServiceCommand(
                bookingId,
                request.ServiceName,
                request.IsIncluded,
                request.Notes,
                request.ServiceId,
                request.BookingItemId
            ),
            ct
        );
        return Created($"/api/bookings/{bookingId}/services/{response.Id}", response);
    }

    [HttpPut("order")]
    [AuthorizePermission("Booking", BookingResource.Actions.Update)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Reorder(
        Guid bookingId,
        [FromBody] ReorderBookingServicesRequest request,
        CancellationToken ct
    ) =>
        Ok(await sender.Send(new ReorderBookingServicesCommand(bookingId, request.OrderedIds), ct));

    [HttpPut("{serviceLineId:guid}")]
    [AuthorizePermission("Booking", BookingResource.Actions.Update)]
    [ProducesResponseType(typeof(BookingServiceResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingServiceResponse>> Update(
        Guid bookingId,
        Guid serviceLineId,
        [FromBody] UpdateBookingServiceRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateBookingServiceCommand(
                    bookingId,
                    serviceLineId,
                    request.ServiceName,
                    request.IsIncluded,
                    request.Notes
                ),
                ct
            )
        );

    [HttpDelete("{serviceLineId:guid}")]
    [AuthorizePermission("Booking", BookingResource.Actions.Update)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Delete(
        Guid bookingId,
        Guid serviceLineId,
        CancellationToken ct
    ) => Ok(await sender.Send(new DeleteBookingServiceCommand(bookingId, serviceLineId), ct));
}
