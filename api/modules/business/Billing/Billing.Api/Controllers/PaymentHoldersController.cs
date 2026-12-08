using Auth.Api.Authorization;
using Billing.Application.Dtos;
using Billing.Application.PaymentHolders.Commands;
using Billing.Application.PaymentHolders.Queries;
using Billing.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Setup.Domain.Pagination;

namespace Billing.Api.Controllers;

[ApiController]
[Route("api")]
[Tags("PaymentHolders")]
[Authorize]
public sealed class PaymentHoldersController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Estado de cuenta completo de la reserva: total, asignado, cobrado, saldo, titulares y
    /// movimientos. Es una sola llamada porque la banda de pagos los muestra siempre juntos.
    /// </summary>
    [HttpGet("bookings/{bookingId:guid}/account")]
    [AuthorizePermission("PaymentHolder", PaymentHolderResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(BookingAccountResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<BookingAccountResponse>> GetAccount(
        Guid bookingId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetBookingAccountQuery(bookingId), ct));

    /// <summary>
    /// Cuentas por cobrar de toda la agencia: qué reservas deben plata y cuánta, ordenadas por
    /// fecha de viaje — lo que sale antes es lo que más urge cobrar.
    /// </summary>
    [HttpGet("receivables")]
    [AuthorizePermission("PaymentHolder", PaymentHolderResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(PagedResponse<ReceivableResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<ReceivableResponse>>> SearchReceivables(
        [FromQuery] SearchReceivablesQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpPost("bookings/{bookingId:guid}/payment-holders")]
    [AuthorizePermission("PaymentHolder", PaymentHolderResource.Actions.Create)]
    [ProducesResponseType(typeof(PaymentHolderResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<PaymentHolderResponse>> Create(
        Guid bookingId,
        [FromBody] CreatePaymentHolderRequest request,
        CancellationToken ct
    )
    {
        var created = await sender.Send(
            new CreatePaymentHolderCommand(bookingId, request.FullName, request.AssignedAmount),
            ct
        );
        return CreatedAtAction(nameof(GetAccount), new { bookingId }, created);
    }

    [HttpPut("payment-holders/{holderId:guid}")]
    [AuthorizePermission("PaymentHolder", PaymentHolderResource.Actions.Update)]
    [ProducesResponseType(typeof(PaymentHolderResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaymentHolderResponse>> Update(
        Guid holderId,
        [FromBody] UpdatePaymentHolderRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdatePaymentHolderCommand(holderId, request.FullName, request.AssignedAmount),
                ct
            )
        );

    [HttpPatch("payment-holders/{holderId:guid}/deactivate")]
    [AuthorizePermission("PaymentHolder", PaymentHolderResource.Actions.Archive)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid holderId, CancellationToken ct)
    {
        await sender.Send(new TogglePaymentHolderCommand(holderId, IsActive: false), ct);
        return NoContent();
    }

    [HttpPatch("payment-holders/{holderId:guid}/activate")]
    [AuthorizePermission("PaymentHolder", PaymentHolderResource.Actions.Archive)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid holderId, CancellationToken ct)
    {
        await sender.Send(new TogglePaymentHolderCommand(holderId, IsActive: true), ct);
        return NoContent();
    }
}
