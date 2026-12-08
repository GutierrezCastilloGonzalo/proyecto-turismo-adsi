using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Purchases.Application.Payables.Dtos;
using Purchases.Application.Payables.Queries;
using Purchases.Application.PurchaseOrders.Dtos;
using Purchases.Application.SupplierPayments.Commands;
using Purchases.Application.SupplierPayments.Dtos;
using Purchases.Domain.Authorization.Resources;
using Storage.Presentation;

namespace Purchases.Api.Controllers;

/// <summary>
/// Pagos a proveedores y cuentas por pagar. Registrar un pago cuelga de su orden
/// (<c>purchase-orders/{id}/payments</c>); un pago ya creado se direcciona por su propio id (mismo
/// criterio que los abonos en Billing). Todo pide <c>SupplierPayment:*</c>, que el Asesor no tiene.
/// </summary>
[ApiController]
[Route("api")]
[Tags("SupplierPayments")]
[Authorize]
public sealed class SupplierPaymentsController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Cuentas por pagar: órdenes enviadas o confirmadas con saldo, por vencimiento, con el saldo
    /// total por moneda de todo el filtro. <c>dueBefore</c> incluye ese día.
    /// </summary>
    [HttpGet("payables")]
    [AuthorizePermission("SupplierPayment", SupplierPaymentResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(PayablesResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PayablesResponse>> SearchPayables(
        [FromQuery] SearchPayablesQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    /// <summary>
    /// Registra un pago contra una orden enviada o confirmada. Devuelve la orden con sus pagos y
    /// el saldo nuevo (200), que es lo que el admin repinta. 422: la orden no está enviada ni
    /// confirmada, o el pago supera el saldo. 409: chocó con otra operación; reintentar.
    /// </summary>
    [HttpPost("purchase-orders/{id:guid}/payments")]
    [AuthorizePermission("SupplierPayment", SupplierPaymentResource.Actions.Create)]
    [ProducesResponseType(typeof(PurchaseOrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PurchaseOrderResponse>> Register(
        Guid id,
        [FromBody] RegisterSupplierPaymentRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new RegisterSupplierPaymentCommand(
                    id,
                    request.Amount,
                    request.PaymentDate,
                    request.Method,
                    request.Reference
                ),
                ct
            )
        );

    /// <summary>
    /// Anula el pago con motivo: queda a la vista y deja de descontar saldo. Devuelve la orden con
    /// el saldo nuevo. 422 si ya estaba anulado.
    /// </summary>
    [HttpPost("supplier-payments/{paymentId:guid}/void")]
    [AuthorizePermission("SupplierPayment", SupplierPaymentResource.Actions.Void)]
    [ProducesResponseType(typeof(PurchaseOrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<PurchaseOrderResponse>> Void(
        Guid paymentId,
        [FromBody] VoidSupplierPaymentRequest request,
        CancellationToken ct
    ) => Ok(await sender.Send(new VoidSupplierPaymentCommand(paymentId, request.Reason), ct));

    /// <summary>
    /// Sube el voucher del pago (multipart, campo <c>file</c>); reemplaza el anterior si había.
    /// Tamaño y tipo los valida el storage contra el <c>[FileConfig]</c> de
    /// <c>SupplierPayment.Receipt</c> (imagen o PDF, hasta 5 MB): 422 si no cumple o si el pago
    /// está anulado.
    /// </summary>
    [HttpPost("supplier-payments/{paymentId:guid}/receipt")]
    [AuthorizePermission("SupplierPayment", SupplierPaymentResource.Actions.Create)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(SupplierPaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<SupplierPaymentResponse>> AttachReceipt(
        Guid paymentId,
        IFormFile file,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new AttachSupplierPaymentReceiptCommand(
                    paymentId,
                    await file.ToStorageDtoAsync(ct)
                ),
                ct
            )
        );
}
