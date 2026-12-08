using FluentValidation;
using MediatR;
using Purchases.Application.PurchaseOrders.Dtos;
using Purchases.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Purchases.Application.PurchaseOrders.Commands;

/// <summary>
/// Cantidad y precio pactados con el proveedor (pueden diferir del estimado de la venta). Sólo en
/// borrador; la orden recalcula su total.
/// </summary>
public sealed record UpdatePurchaseOrderLineCommand(
    Guid PurchaseOrderId,
    Guid LineId,
    decimal Quantity,
    decimal UnitPrice
) : IRequest<PurchaseOrderResponse>;

public sealed class UpdatePurchaseOrderLineValidator
    : AbstractValidator<UpdatePurchaseOrderLineCommand>
{
    /// <summary>
    /// Mayor valor de una columna <c>numeric(12,2)</c>. Más grande, Postgres responde 22003 (500)
    /// en vez de un 400 legible.
    /// </summary>
    public const decimal MaxAmount = 9_999_999_999.99m;

    public UpdatePurchaseOrderLineValidator()
    {
        RuleFor(x => x.PurchaseOrderId).NotEmpty().WithMessage("La orden es obligatoria.");
        RuleFor(x => x.LineId).NotEmpty().WithMessage("La línea es obligatoria.");
        RuleFor(x => x.Quantity)
            .GreaterThan(0)
            .WithMessage("La cantidad debe ser mayor a 0.")
            .PrecisionScale(12, 2, ignoreTrailingZeros: true)
            .WithMessage("La cantidad admite como máximo 10 enteros y 2 decimales.");
        RuleFor(x => x.UnitPrice)
            .GreaterThanOrEqualTo(0)
            .WithMessage("El precio unitario no puede ser negativo.")
            .PrecisionScale(12, 2, ignoreTrailingZeros: true)
            .WithMessage("El precio unitario admite como máximo 10 enteros y 2 decimales.");
        // Cada factor ya cabe; el producto (total de la línea) también tiene que caber. Se
        // comprueban los factores primero para no desbordar el decimal al multiplicar.
        RuleFor(x => x)
            .Must(x =>
                x.Quantity <= MaxAmount
                && x.UnitPrice <= MaxAmount
                && x.Quantity * x.UnitPrice <= MaxAmount
            )
            .WithName("LineTotal")
            .WithMessage($"El total de la línea no puede superar {MaxAmount:N2}.");
    }
}

public sealed class UpdatePurchaseOrderLineHandler(
    IUnitOfWork uow,
    IValidator<UpdatePurchaseOrderLineCommand> validator,
    IPurchaseOrderRepository orders,
    ISupplierPaymentRepository payments
) : CommandHandler<UpdatePurchaseOrderLineCommand, PurchaseOrderResponse>(uow, validator)
{
    protected override async Task<PurchaseOrderResponse> Execute(
        UpdatePurchaseOrderLineCommand request,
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

        order.UpdateLine(request.LineId, request.Quantity, request.UnitPrice);

        return await PurchaseOrderResponseComposer.ComposeAsync(order, payments, ct);
    }
}
