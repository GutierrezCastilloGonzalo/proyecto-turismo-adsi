using FluentValidation;
using MediatR;
using Purchases.Application.PurchaseOrders.Dtos;
using Purchases.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Purchases.Application.PurchaseOrders.Commands;

/// <summary>
/// Quita una línea del borrador. La fila se borra, así que el costo de la venta queda libre para
/// otra orden (o para borrarse en Sales). Una orden sin líneas sigue existiendo como borrador.
/// </summary>
public sealed record RemovePurchaseOrderLineCommand(Guid PurchaseOrderId, Guid LineId)
    : IRequest<PurchaseOrderResponse>;

public sealed class RemovePurchaseOrderLineValidator
    : AbstractValidator<RemovePurchaseOrderLineCommand>
{
    public RemovePurchaseOrderLineValidator()
    {
        RuleFor(x => x.PurchaseOrderId).NotEmpty().WithMessage("La orden es obligatoria.");
        RuleFor(x => x.LineId).NotEmpty().WithMessage("La línea es obligatoria.");
    }
}

public sealed class RemovePurchaseOrderLineHandler(
    IUnitOfWork uow,
    IValidator<RemovePurchaseOrderLineCommand> validator,
    IPurchaseOrderRepository orders,
    ISupplierPaymentRepository payments
) : CommandHandler<RemovePurchaseOrderLineCommand, PurchaseOrderResponse>(uow, validator)
{
    protected override async Task<PurchaseOrderResponse> Execute(
        RemovePurchaseOrderLineCommand request,
        CancellationToken ct
    )
    {
        var order =
            await orders.FindDetailByIdForUpdateAsync(request.PurchaseOrderId, ct)
            ?? throw new NotFoundException(
                $"Orden de compra con Id '{request.PurchaseOrderId}' no encontrada."
            );
        if (order.Lines.All(l => l.Id != request.LineId))
            throw new NotFoundException(
                $"Línea con Id '{request.LineId}' no encontrada en esta orden."
            );

        order.RemoveLine(request.LineId);

        return await PurchaseOrderResponseComposer.ComposeAsync(order, payments, ct);
    }
}
