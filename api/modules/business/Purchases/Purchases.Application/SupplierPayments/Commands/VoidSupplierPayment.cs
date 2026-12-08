using FluentValidation;
using MediatR;
using Purchases.Application.PurchaseOrders.Dtos;
using Purchases.Domain.Entities;
using Purchases.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Purchases.Application.SupplierPayments.Commands;

/// <summary>
/// Anula un pago con motivo (soft delete): queda a la vista pero deja de descontar saldo. Un pago
/// mal cargado no se edita: se anula y se registra de nuevo. Devuelve la orden con el saldo nuevo.
/// </summary>
public sealed record VoidSupplierPaymentCommand(Guid PaymentId, string Reason)
    : IRequest<PurchaseOrderResponse>;

public sealed class VoidSupplierPaymentValidator : AbstractValidator<VoidSupplierPaymentCommand>
{
    public VoidSupplierPaymentValidator()
    {
        RuleFor(x => x.PaymentId).NotEmpty().WithMessage("El pago es obligatorio.");
        // Igual que el dominio: se mide lo que se guarda, sin los espacios de los bordes.
        RuleFor(x => x.Reason)
            .Must(r => !string.IsNullOrWhiteSpace(r))
            .WithMessage("El motivo de anulación es obligatorio.")
            .Must(r => (r?.Trim().Length ?? 0) <= SupplierPayment.VoidReasonMaxLength)
            .WithMessage(
                $"El motivo no puede superar {SupplierPayment.VoidReasonMaxLength} caracteres."
            );
    }
}

public sealed class VoidSupplierPaymentHandler(
    IUnitOfWork uow,
    IValidator<VoidSupplierPaymentCommand> validator,
    IPurchaseOrderRepository orders,
    ISupplierPaymentRepository payments
) : CommandHandler<VoidSupplierPaymentCommand, PurchaseOrderResponse>(uow, validator)
{
    protected override async Task<PurchaseOrderResponse> Execute(
        VoidSupplierPaymentCommand request,
        CancellationToken ct
    )
    {
        // Contrato de locks: la orden del pago se lee sin cargar el pago, se bloquea la orden y
        // recién entonces se carga el pago. Así un pago que se está registrando en esa orden
        // termina antes, y uno que llega después ve el saldo ya liberado.
        var orderId =
            await payments.FindOrderIdAsync(request.PaymentId, ct)
            ?? throw new NotFoundException(
                $"Pago a proveedor con Id '{request.PaymentId}' no encontrado."
            );
        var order =
            await orders.FindDetailByIdForUpdateAsync(orderId, ct)
            ?? throw new NotFoundException($"Orden de compra con Id '{orderId}' no encontrada.");
        var payment =
            await payments.FindByIdAsync(request.PaymentId, ct)
            ?? throw new NotFoundException(
                $"Pago a proveedor con Id '{request.PaymentId}' no encontrado."
            );

        payment.Void(request.Reason);

        // La consulta del composer devuelve esta misma instancia rastreada, ya anulada: lo pagado
        // sale sin ella aunque la base todavía no lo sepa.
        return await PurchaseOrderResponseComposer.ComposeAsync(order, payments, ct);
    }
}
