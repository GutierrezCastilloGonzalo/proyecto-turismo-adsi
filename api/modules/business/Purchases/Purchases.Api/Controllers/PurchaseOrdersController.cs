using Auth.Api.Authorization;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Purchases.Application.PurchaseOrders.Commands;
using Purchases.Application.PurchaseOrders.Dtos;
using Purchases.Application.PurchaseOrders.Queries;
using Purchases.Domain.Authorization.Resources;
using Setup.Domain.Pagination;

namespace Purchases.Api.Controllers;

/// <summary>
/// Órdenes de compra a proveedores. Las que cuelgan de una reserva van bajo
/// <c>bookings/{bookingId}</c>; una orden ya creada se direcciona por su propio id (mismo criterio
/// que titulares en Billing).
/// </summary>
[ApiController]
[Route("api")]
[Tags("PurchaseOrders")]
[Authorize]
public sealed class PurchaseOrdersController(ISender sender) : ControllerBase
{
    /// <summary>Tab "Compras" de la reserva: sus órdenes con total, pagado, saldo y avisos.</summary>
    [HttpGet("bookings/{bookingId:guid}/purchase-orders")]
    [AuthorizePermission("PurchaseOrder", PurchaseOrderResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(IReadOnlyList<PurchaseOrderResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PurchaseOrderResponse>>> ListByBooking(
        Guid bookingId,
        CancellationToken ct
    ) => Ok(await sender.Send(new GetBookingPurchaseOrdersQuery(bookingId), ct));

    /// <summary>
    /// Genera órdenes desde los costos del itinerario. Sin cuerpo (o <c>costIds</c> null) toma
    /// todos los elegibles; devuelve las órdenes creadas, los borradores ampliados y lo omitido.
    /// </summary>
    [HttpPost("bookings/{bookingId:guid}/purchase-orders/generate")]
    [AuthorizePermission("PurchaseOrder", PurchaseOrderResource.Actions.Create)]
    [ProducesResponseType(typeof(GeneratePurchaseOrdersResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GeneratePurchaseOrdersResponse>> Generate(
        Guid bookingId,
        [FromBody] GeneratePurchaseOrdersRequest? request,
        CancellationToken ct
    ) => Ok(await sender.Send(new GeneratePurchaseOrdersCommand(bookingId, request?.CostIds), ct));

    /// <summary>
    /// Órdenes de la más nueva a la más vieja, anuladas incluidas, con total, pagado, saldo y
    /// avisos. La sección "Órdenes de compra/servicios" de la ficha del proveedor la pide con
    /// <c>supplierId</c>; <c>status</c> deja un solo estado (<c>DRAFT</c>, <c>SENT</c>,
    /// <c>CONFIRMED</c> o <c>CANCELLED</c>). 400 si el estado no existe o la página está fuera
    /// de rango.
    /// </summary>
    [HttpGet("purchase-orders")]
    [AuthorizePermission("PurchaseOrder", PurchaseOrderResource.Actions.ViewResource)]
    [ProducesResponseType(
        typeof(PagedResponse<PurchaseOrderSummaryResponse>),
        StatusCodes.Status200OK
    )]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<PurchaseOrderSummaryResponse>>> Search(
        [FromQuery] SearchPurchaseOrdersQuery query,
        CancellationToken ct
    ) => Ok(await sender.Send(query, ct));

    [HttpGet("purchase-orders/{id:guid}")]
    [AuthorizePermission("PurchaseOrder", PurchaseOrderResource.Actions.ViewResource)]
    [ProducesResponseType(typeof(PurchaseOrderResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PurchaseOrderResponse>> Get(Guid id, CancellationToken ct) =>
        Ok(await sender.Send(new GetPurchaseOrderQuery(id), ct));

    /// <summary>Notas y vencimiento; se reemplazan ambos.</summary>
    [HttpPut("purchase-orders/{id:guid}")]
    [AuthorizePermission("PurchaseOrder", PurchaseOrderResource.Actions.Update)]
    [ProducesResponseType(typeof(PurchaseOrderResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PurchaseOrderResponse>> Update(
        Guid id,
        [FromBody] UpdatePurchaseOrderRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdatePurchaseOrderCommand(id, request.Notes, request.PaymentDueDate),
                ct
            )
        );

    [HttpPut("purchase-orders/{id:guid}/lines/{lineId:guid}")]
    [AuthorizePermission("PurchaseOrder", PurchaseOrderResource.Actions.Update)]
    [ProducesResponseType(typeof(PurchaseOrderResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PurchaseOrderResponse>> UpdateLine(
        Guid id,
        Guid lineId,
        [FromBody] UpdatePurchaseOrderLineRequest request,
        CancellationToken ct
    ) =>
        Ok(
            await sender.Send(
                new UpdatePurchaseOrderLineCommand(id, lineId, request.Quantity, request.UnitPrice),
                ct
            )
        );

    /// <summary>Quita la línea del borrador y libera el costo de la venta. Devuelve la orden.</summary>
    [HttpDelete("purchase-orders/{id:guid}/lines/{lineId:guid}")]
    [AuthorizePermission("PurchaseOrder", PurchaseOrderResource.Actions.Update)]
    [ProducesResponseType(typeof(PurchaseOrderResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PurchaseOrderResponse>> RemoveLine(
        Guid id,
        Guid lineId,
        CancellationToken ct
    ) => Ok(await sender.Send(new RemovePurchaseOrderLineCommand(id, lineId), ct));

    /// <summary>Borrador → enviada. Exige al menos una línea; las líneas quedan fijas.</summary>
    [HttpPost("purchase-orders/{id:guid}/send")]
    [AuthorizePermission("PurchaseOrder", PurchaseOrderResource.Actions.ChangeStatus)]
    [ProducesResponseType(typeof(PurchaseOrderResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PurchaseOrderResponse>> SendToSupplier(
        Guid id,
        CancellationToken ct
    ) => Ok(await sender.Send(new SendPurchaseOrderCommand(id), ct));

    /// <summary>Enviada → confirmada, con el código que devolvió el proveedor.</summary>
    [HttpPost("purchase-orders/{id:guid}/confirm")]
    [AuthorizePermission("PurchaseOrder", PurchaseOrderResource.Actions.ChangeStatus)]
    [ProducesResponseType(typeof(PurchaseOrderResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PurchaseOrderResponse>> Confirm(
        Guid id,
        [FromBody] ConfirmPurchaseOrderRequest request,
        CancellationToken ct
    ) => Ok(await sender.Send(new ConfirmPurchaseOrderCommand(id, request.ConfirmationCode), ct));

    /// <summary>Anula (final) con motivo. Suelta los costos de la venta; lo pagado queda a devolver.</summary>
    [HttpPost("purchase-orders/{id:guid}/cancel")]
    [AuthorizePermission("PurchaseOrder", PurchaseOrderResource.Actions.Cancel)]
    [ProducesResponseType(typeof(PurchaseOrderResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PurchaseOrderResponse>> Cancel(
        Guid id,
        [FromBody] CancelPurchaseOrderRequest request,
        CancellationToken ct
    ) => Ok(await sender.Send(new CancelPurchaseOrderCommand(id, request.Reason), ct));
}
