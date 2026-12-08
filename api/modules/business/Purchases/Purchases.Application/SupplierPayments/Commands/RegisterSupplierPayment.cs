using FluentValidation;
using MediatR;
using Purchases.Application.PurchaseOrders.Dtos;
using Purchases.Domain.Entities;
using Purchases.Domain.Enums;
using Purchases.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Purchases.Application.SupplierPayments.Commands;

/// <summary>
/// Registra un pago al proveedor contra una orden enviada o confirmada, en la moneda de la orden.
/// Sin verificación: registra quien paga. Devuelve la orden con sus pagos y el saldo nuevo.
/// </summary>
public sealed record RegisterSupplierPaymentCommand(
    Guid PurchaseOrderId,
    decimal Amount,
    DateTimeOffset PaymentDate,
    SupplierPaymentMethod? Method,
    string? Reference
) : IRequest<PurchaseOrderResponse>;

public sealed class RegisterSupplierPaymentValidator
    : AbstractValidator<RegisterSupplierPaymentCommand>
{
    public RegisterSupplierPaymentValidator()
    {
        RuleFor(x => x.PurchaseOrderId).NotEmpty().WithMessage("La orden es obligatoria.");
        // numeric(12,2): con más decimales Postgres redondea lo validado, y con más enteros
        // responde 22003 (500). Acá ambos son un 400 legible.
        RuleFor(x => x.Amount)
            .GreaterThan(0)
            .WithMessage("El monto debe ser mayor a cero.")
            .PrecisionScale(12, 2, ignoreTrailingZeros: true)
            .WithMessage("El monto admite como máximo 10 enteros y 2 decimales.");
        RuleFor(x => x.PaymentDate).NotEmpty().WithMessage("La fecha de pago es obligatoria.");
        // Nullable a propósito: con el enum a secas, un JSON sin "method" llegaría como Transfer
        // (el 0) sin que nadie lo note. JsonStringEnumConverter también acepta enteros: un 99
        // llegaría como método, de ahí el IsInEnum.
        RuleFor(x => x.Method)
            .NotNull()
            .WithMessage("El método de pago es obligatorio.")
            .IsInEnum()
            .WithMessage("El método de pago no es válido.");
        // Igual que el dominio: se mide lo que se guarda, sin los espacios de los bordes.
        RuleFor(x => x.Reference)
            .Must(r => (r?.Trim().Length ?? 0) <= SupplierPayment.ReferenceMaxLength)
            .WithMessage(
                $"La referencia no puede superar {SupplierPayment.ReferenceMaxLength} caracteres."
            );
    }
}

public sealed class RegisterSupplierPaymentHandler(
    IUnitOfWork uow,
    IValidator<RegisterSupplierPaymentCommand> validator,
    IPurchaseOrderRepository orders,
    ISupplierPaymentRepository payments
) : CommandHandler<RegisterSupplierPaymentCommand, PurchaseOrderResponse>(uow, validator)
{
    protected override async Task<PurchaseOrderResponse> Execute(
        RegisterSupplierPaymentCommand request,
        CancellationToken ct
    )
    {
        // Contrato de locks: primero la orden bloqueada, recién después lo pagado. Un segundo pago
        // a la misma orden espera acá a que el primero confirme y su suma ya lo incluye; sumado
        // antes del lock, los dos verían el mismo saldo y entre ambos sobrepagarían.
        var order =
            await orders.FindDetailByIdForUpdateAsync(request.PurchaseOrderId, ct)
            ?? throw new NotFoundException(
                $"Orden de compra con Id '{request.PurchaseOrderId}' no encontrada."
            );

        var paid = await payments.SumActiveByOrdersAsync([order.Id], ct);
        order.EnsureCanReceivePayment(paid.GetValueOrDefault(order.Id), request.Amount);

        // Se lee antes de agregar el nuevo, que no está en la base hasta el SaveChanges.
        var previous = await payments.ListByOrderAsync(order.Id, ct);
        var payment = SupplierPayment.Register(
            order.Id,
            request.Amount,
            request.PaymentDate,
            request.Method!.Value,
            request.Reference
        );
        payments.Add(payment);

        return PurchaseOrderResponseComposer.Compose(order, [payment, .. previous]);
    }
}
