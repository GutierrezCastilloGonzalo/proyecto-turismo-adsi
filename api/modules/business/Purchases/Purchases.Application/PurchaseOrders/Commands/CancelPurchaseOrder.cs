using FluentValidation;
using MediatR;
using Purchases.Application.PurchaseOrders.Dtos;
using Purchases.Domain.Entities;
using Purchases.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Purchases.Application.PurchaseOrders.Commands;

/// <summary>
/// Anula la orden desde cualquier estado vivo (final). Las líneas se conservan como foto pero
/// sueltan su costo (<c>BookingItineraryCostId = null</c>): el costo de la venta queda libre para
/// otra orden o para borrarse en Sales. Lo ya pagado no se toca y queda como devolución pendiente.
/// </summary>
public sealed record CancelPurchaseOrderCommand(Guid PurchaseOrderId, string Reason)
    : IRequest<PurchaseOrderResponse>;

public sealed class CancelPurchaseOrderValidator : AbstractValidator<CancelPurchaseOrderCommand>
{
    public CancelPurchaseOrderValidator()
    {
        RuleFor(x => x.PurchaseOrderId).NotEmpty().WithMessage("La orden es obligatoria.");
        // Igual que el dominio: se mide lo que se guarda, sin los espacios de los bordes.
        RuleFor(x => x.Reason)
            .Must(r => !string.IsNullOrWhiteSpace(r))
            .WithMessage("El motivo de anulación es obligatorio.")
            .Must(r => (r?.Trim().Length ?? 0) <= PurchaseOrder.CancellationReasonMaxLength)
            .WithMessage(
                $"El motivo no puede superar {PurchaseOrder.CancellationReasonMaxLength} caracteres."
            );
    }
}

public sealed class CancelPurchaseOrderHandler(
    IUnitOfWork uow,
    IValidator<CancelPurchaseOrderCommand> validator,
    IPurchaseOrderRepository orders,
    ISupplierPaymentRepository payments
) : CommandHandler<CancelPurchaseOrderCommand, PurchaseOrderResponse>(uow, validator)
{
    protected override async Task<PurchaseOrderResponse> Execute(
        CancelPurchaseOrderCommand request,
        CancellationToken ct
    )
    {
        // Rastreada y con líneas: si no, el DetachCost de las líneas no se persistiría y el costo
        // seguiría bloqueado por el índice único y la FK Restrict.
        var order =
            await orders.FindDetailByIdForUpdateAsync(request.PurchaseOrderId, ct)
            ?? throw new NotFoundException(
                $"Orden de compra con Id '{request.PurchaseOrderId}' no encontrada."
            );

        order.Cancel(request.Reason);

        return await PurchaseOrderResponseComposer.ComposeAsync(order, payments, ct);
    }
}
