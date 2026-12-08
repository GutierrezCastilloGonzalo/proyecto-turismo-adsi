using Auth.Api.Authorization;
using Billing.Application.Dtos;
using Billing.Application.Payments.Commands;
using Billing.Application.Payments.Queries;
using Billing.Domain.Authorization.Resources;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Setup.Domain.Pagination;
using Storage.Presentation;

namespace Billing.Api.Controllers;

[ApiController]
[Route("api")]
[Tags("Payments")]
[Authorize]
public sealed class PaymentsController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Bandeja transversal de movimientos. Con <c>status=Verifying</c> es la cola de aprobación:
    /// quien valida contra el banco no sabe en qué reservas hay algo esperando.
    /// </summary>
    [HttpGet("payments")]
    [AuthorizePermission("Payment", PaymentResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(PagedResponse<PaymentInboxItemResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<PaymentInboxItemResponse>>> Search(
        [FromQuery] SearchPaymentsQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpPost("payment-holders/{holderId:guid}/payments")]
    [AuthorizePermission("Payment", PaymentResource.Actions.Create)]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<PaymentResponse>> Register(
        Guid holderId,
        [FromBody] RegisterPaymentRequest request,
        CancellationToken ct
    )
    {
        var created = await sender.Send(
            new RegisterPaymentCommand(
                holderId,
                request.Amount,
                request.Currency,
                request.ExchangeRate,
                request.PaymentDate,
                request.Method,
                request.Reference
            ),
            ct
        );
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("payments/{paymentId:guid}")]
    [AuthorizePermission("Payment", PaymentResource.Actions.Update)]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaymentResponse>> Update(
        Guid paymentId,
        [FromBody] UpdatePaymentRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdatePaymentCommand(
                    paymentId,
                    request.Amount,
                    request.Currency,
                    request.ExchangeRate,
                    request.PaymentDate,
                    request.Method,
                    request.Reference
                ),
                ct
            )
        );

    /// <summary>
    /// Aprueba el abono contra el banco. Permiso propio: quien lo registra no debería validarlo.
    /// </summary>
    [HttpPatch("payments/{paymentId:guid}/approve")]
    [AuthorizePermission("Payment", PaymentResource.Actions.ChangeStatus)]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaymentResponse>> Approve(
        Guid paymentId,
        CancellationToken ct
    ) => Ok(await sender.Send(new ReviewPaymentCommand(paymentId, Approve: true), ct));

    [HttpPatch("payments/{paymentId:guid}/reject")]
    [AuthorizePermission("Payment", PaymentResource.Actions.ChangeStatus)]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaymentResponse>> Reject(Guid paymentId, CancellationToken ct) =>
        Ok(await sender.Send(new ReviewPaymentCommand(paymentId, Approve: false), ct));

    /// <summary>Devolución total o parcial: crea un movimiento en contra, no toca el original.</summary>
    [HttpPost("payments/{paymentId:guid}/refund")]
    [AuthorizePermission("Payment", PaymentResource.Actions.Refund)]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<PaymentResponse>> Refund(
        Guid paymentId,
        [FromBody] RefundPaymentRequest request,
        CancellationToken ct
    )
    {
        var created = await sender.Send(
            new RefundPaymentCommand(
                paymentId,
                request.Amount,
                request.ExchangeRate,
                request.PaymentDate,
                request.Method,
                request.Reference
            ),
            ct
        );
        return StatusCode(StatusCodes.Status201Created, created);
    }

    /// <summary>
    /// Sube el voucher del abono. Multipart: el archivo llega como IFormFile. El tamaño y el MIME
    /// los valida el storage contra el <c>[FileConfig]</c> de <c>Payment.Receipt</c>, así que el
    /// admin y la API no pueden discrepar sobre qué se acepta. Reemplaza el anterior si había.
    /// </summary>
    [HttpPost("payments/{paymentId:guid}/receipt")]
    [AuthorizePermission("Payment", PaymentResource.Actions.Update)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaymentResponse>> AttachReceipt(
        Guid paymentId,
        IFormFile file,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new AttachPaymentReceiptCommand(paymentId, await file.ToStorageDtoAsync(ct)),
                ct
            )
        );

    [HttpPatch("payments/{paymentId:guid}/deactivate")]
    [AuthorizePermission("Payment", PaymentResource.Actions.Archive)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Deactivate(Guid paymentId, CancellationToken ct)
    {
        await sender.Send(new TogglePaymentCommand(paymentId, IsActive: false), ct);
        return NoContent();
    }

    [HttpPatch("payments/{paymentId:guid}/activate")]
    [AuthorizePermission("Payment", PaymentResource.Actions.Archive)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Activate(Guid paymentId, CancellationToken ct)
    {
        await sender.Send(new TogglePaymentCommand(paymentId, IsActive: true), ct);
        return NoContent();
    }
}
