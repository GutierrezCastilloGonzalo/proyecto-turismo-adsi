using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Passengers.Application.Dtos;
using Passengers.Application.Passengers.Commands;
using Passengers.Application.Passengers.Queries;
using Passengers.Domain.Authorization.Resources;

namespace Passengers.Api.Controllers;

[ApiController]
[Route("api")]
[Tags("Passengers")]
[Authorize]
public sealed class PassengersController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Quiénes viajan en esta reserva, cruzado contra el PAX de la cabecera (<c>TotalSeats</c>).
    /// </summary>
    [HttpGet("bookings/{bookingId:guid}/passengers")]
    [AuthorizePermission("Passenger", PassengerResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(BookingRosterResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingRosterResponse>> GetRoster(
        Guid bookingId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetBookingRosterQuery(bookingId), ct));

    /// <summary>
    /// Agrega un pasajero a la reserva. Sólo el nombre es obligatorio: el resto llega
    /// cuando el titular manda las fotos de los pasaportes.
    /// </summary>
    [HttpPost("bookings/{bookingId:guid}/passengers")]
    [AuthorizePermission("Passenger", PassengerResource.Actions.Create)]
    [ProducesResponseType(typeof(PassengerResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<PassengerResponse>> Create(
        Guid bookingId,
        [FromBody] CreatePassengerRequest request,
        CancellationToken ct
    )
    {
        var created = await sender.Send(
            new CreatePassengerCommand(
                bookingId,
                request.FullName,
                request.Nationality,
                request.DocumentType,
                request.DocumentNumber,
                request.BirthDate,
                request.PickupLocation,
                request.DietaryRestrictions,
                request.MedicalNotes,
                request.EmergencyContactName,
                request.EmergencyContactPhone
            ),
            ct
        );

        return CreatedAtAction(nameof(Create), new { bookingId }, created);
    }

    [HttpPut("passengers/{passengerId:guid}")]
    [AuthorizePermission("Passenger", PassengerResource.Actions.Update)]
    [ProducesResponseType(typeof(PassengerResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PassengerResponse>> Update(
        Guid passengerId,
        [FromBody] UpdatePassengerRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdatePassengerCommand(
                    passengerId,
                    request.FullName,
                    request.Nationality,
                    request.DocumentType,
                    request.DocumentNumber,
                    request.BirthDate,
                    request.PickupLocation,
                    request.DietaryRestrictions,
                    request.MedicalNotes,
                    request.EmergencyContactName,
                    request.EmergencyContactPhone
                ),
                ct
            )
        );

    [HttpPatch("passengers/{passengerId:guid}/deactivate")]
    [AuthorizePermission("Passenger", PassengerResource.Actions.Archive)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid passengerId, CancellationToken ct)
    {
        await sender.Send(new TogglePassengerCommand(passengerId, IsActive: false), ct);
        return NoContent();
    }

    [HttpPatch("passengers/{passengerId:guid}/activate")]
    [AuthorizePermission("Passenger", PassengerResource.Actions.Archive)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid passengerId, CancellationToken ct)
    {
        await sender.Send(new TogglePassengerCommand(passengerId, IsActive: true), ct);
        return NoContent();
    }
}
