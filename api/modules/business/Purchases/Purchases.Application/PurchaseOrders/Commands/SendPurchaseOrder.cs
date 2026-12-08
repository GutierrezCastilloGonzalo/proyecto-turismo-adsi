using FluentValidation;
using MediatR;
using Purchases.Application.PurchaseOrders.Dtos;
using Purchases.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Purchases.Application.PurchaseOrders.Commands;

/// <summary>
/// Borrador → enviada: se le pidió el servicio al proveedor. Exige al menos una línea; desde acá
/// las líneas y el total quedan fijos y la orden admite pagos.
/// </summary>
public sealed record SendPurchaseOrderCommand(Guid PurchaseOrderId)
    : IRequest<PurchaseOrderResponse>;

public sealed class SendPurchaseOrderValidator : AbstractValidator<SendPurchaseOrderCommand>
{
    public SendPurchaseOrderValidator()
    {
        RuleFor(x => x.PurchaseOrderId).NotEmpty().WithMessage("La orden es obligatoria.");
    }
}

public sealed class SendPurchaseOrderHandler(
    IUnitOfWork uow,
    IValidator<SendPurchaseOrderCommand> validator,
    IPurchaseOrderRepository orders,
    ISupplierPaymentRepository payments
) : CommandHandler<SendPurchaseOrderCommand, PurchaseOrderResponse>(uow, validator)
{
    protected override async Task<PurchaseOrderResponse> Execute(
        SendPurchaseOrderCommand request,
        CancellationToken ct
    )
    {
        var order =
            await orders.FindDetailByIdForUpdateAsync(request.PurchaseOrderId, ct)
            ?? throw new NotFoundException(
                $"Orden de compra con Id '{request.PurchaseOrderId}' no encontrada."
            );

        order.Send();

        return await PurchaseOrderResponseComposer.ComposeAsync(order, payments, ct);
    }
}
