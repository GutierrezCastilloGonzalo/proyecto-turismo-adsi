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
/// Enviada → confirmada, con el código que devolvió el proveedor (localizador, número de
/// reserva del hotel). Sólo desde SENT.
/// </summary>
public sealed record ConfirmPurchaseOrderCommand(Guid PurchaseOrderId, string ConfirmationCode)
    : IRequest<PurchaseOrderResponse>;

public sealed class ConfirmPurchaseOrderValidator : AbstractValidator<ConfirmPurchaseOrderCommand>
{
    public ConfirmPurchaseOrderValidator()
    {
        RuleFor(x => x.PurchaseOrderId).NotEmpty().WithMessage("La orden es obligatoria.");
        // Igual que el dominio: se mide lo que se guarda, sin los espacios de los bordes.
        RuleFor(x => x.ConfirmationCode)
            .Must(c => !string.IsNullOrWhiteSpace(c))
            .WithMessage("El código de confirmación del proveedor es obligatorio.")
            .Must(c => (c?.Trim().Length ?? 0) <= PurchaseOrder.ConfirmationCodeMaxLength)
            .WithMessage(
                $"El código de confirmación no puede superar {PurchaseOrder.ConfirmationCodeMaxLength} caracteres."
            );
    }
}

public sealed class ConfirmPurchaseOrderHandler(
    IUnitOfWork uow,
    IValidator<ConfirmPurchaseOrderCommand> validator,
    IPurchaseOrderRepository orders,
    ISupplierPaymentRepository payments
) : CommandHandler<ConfirmPurchaseOrderCommand, PurchaseOrderResponse>(uow, validator)
{
    protected override async Task<PurchaseOrderResponse> Execute(
        ConfirmPurchaseOrderCommand request,
        CancellationToken ct
    )
    {
        var order =
            await orders.FindDetailByIdForUpdateAsync(request.PurchaseOrderId, ct)
            ?? throw new NotFoundException(
                $"Orden de compra con Id '{request.PurchaseOrderId}' no encontrada."
            );

        order.Confirm(request.ConfirmationCode);

        return await PurchaseOrderResponseComposer.ComposeAsync(order, payments, ct);
    }
}
