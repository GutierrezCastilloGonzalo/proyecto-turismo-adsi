using MediatR;
using Purchases.Application.PurchaseOrders.Dtos;
using Purchases.Domain.Repositories;
using Setup.Domain.Exceptions;

namespace Purchases.Application.PurchaseOrders.Queries;

/// <summary>Detalle de una orden con sus líneas y derivados de pago.</summary>
public sealed record GetPurchaseOrderQuery(Guid Id) : IRequest<PurchaseOrderResponse>;

public sealed class GetPurchaseOrderQueryHandler(
    IPurchaseOrderRepository orders,
    ISupplierPaymentRepository payments
) : IRequestHandler<GetPurchaseOrderQuery, PurchaseOrderResponse>
{
    public async Task<PurchaseOrderResponse> Handle(
        GetPurchaseOrderQuery request,
        CancellationToken ct
    )
    {
        var order =
            await orders.FindDetailByIdAsync(request.Id, ct)
            ?? throw new NotFoundException($"Orden de compra con Id '{request.Id}' no encontrada.");

        return await PurchaseOrderResponseComposer.ComposeAsync(order, payments, ct);
    }
}
