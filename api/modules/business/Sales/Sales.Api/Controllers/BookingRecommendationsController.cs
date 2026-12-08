using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sales.Application.Bookings.Dtos;
using Sales.Application.Bookings.Recommendations.Commands;
using Sales.Application.Bookings.Recommendations.Dtos;
using Sales.Application.Bookings.Recommendations.Queries;
using Sales.Domain.Authorization.Resources;

namespace Sales.Api.Controllers;

[ApiController]
[Route("api/bookings/{bookingId:guid}/recommendations")]
[Tags("Bookings")]
[Authorize]
public sealed class BookingRecommendationsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [AuthorizePermission("Booking", BookingResource.Actions.ViewResource)]
    [ProducesResponseType(
        typeof(IReadOnlyList<BookingRecommendationResponse>),
        StatusCodes.Status200OK
    )]
    public async Task<ActionResult<IReadOnlyList<BookingRecommendationResponse>>> List(
        Guid bookingId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetBookingRecommendationsQuery(bookingId), ct));

    [HttpPost]
    [AuthorizePermission("Booking", BookingResource.Actions.Update)]
    [ProducesResponseType(typeof(BookingRecommendationResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<BookingRecommendationResponse>> Create(
        Guid bookingId,
        [FromBody] CreateBookingRecommendationRequest request,
        CancellationToken ct
    )
    {
        var response = await sender.Send(
            new CreateBookingRecommendationCommand(
                bookingId,
                request.RecommendationText,
                request.RecommendationId,
                request.BookingItemId
            ),
            ct
        );
        return Created($"/api/bookings/{bookingId}/recommendations/{response.Id}", response);
    }

    [HttpPut("order")]
    [AuthorizePermission("Booking", BookingResource.Actions.Update)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Reorder(
        Guid bookingId,
        [FromBody] ReorderBookingRecommendationsRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new ReorderBookingRecommendationsCommand(bookingId, request.OrderedIds),
                ct
            )
        );

    [HttpPut("{recommendationLineId:guid}")]
    [AuthorizePermission("Booking", BookingResource.Actions.Update)]
    [ProducesResponseType(typeof(BookingRecommendationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingRecommendationResponse>> Update(
        Guid bookingId,
        Guid recommendationLineId,
        [FromBody] UpdateBookingRecommendationRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdateBookingRecommendationCommand(
                    bookingId,
                    recommendationLineId,
                    request.RecommendationText
                ),
                ct
            )
        );

    [HttpDelete("{recommendationLineId:guid}")]
    [AuthorizePermission("Booking", BookingResource.Actions.Update)]
    [ProducesResponseType(typeof(MessageResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MessageResponse>> Delete(
        Guid bookingId,
        Guid recommendationLineId,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new DeleteBookingRecommendationCommand(bookingId, recommendationLineId),
                ct
            )
        );
}
