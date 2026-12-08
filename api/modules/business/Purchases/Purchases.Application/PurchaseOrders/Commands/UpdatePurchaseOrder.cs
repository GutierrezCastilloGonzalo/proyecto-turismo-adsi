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
/// Notas para el proveedor y vencimiento del pago. Se editan mientras la orden esté viva (incluso
/// enviada o confirmada); ambos campos se reemplazan, null los borra.
/// </summary>
public sealed record UpdatePurchaseOrderCommand(
    Guid PurchaseOrderId,
    string? Notes,
    DateOnly? PaymentDueDate
) : IRequest<PurchaseOrderResponse>;

public sealed class UpdatePurchaseOrderValidator : AbstractValidator<UpdatePurchaseOrderCommand>
{
    public UpdatePurchaseOrderValidator()
    {
        RuleFor(x => x.PurchaseOrderId).NotEmpty().WithMessage("La orden es obligatoria.");
        // Igual que el dominio: se mide lo que se guarda, sin los espacios de los bordes.
        RuleFor(x => x.Notes)
            .Must(n => (n?.Trim().Length ?? 0) <= PurchaseOrder.NotesMaxLength)
            .WithMessage($"Las notas no pueden superar {PurchaseOrder.NotesMaxLength} caracteres.");
    }
}

public sealed class UpdatePurchaseOrderHandler(
    IUnitOfWork uow,
    IValidator<UpdatePurchaseOrderCommand> validator,
    IPurchaseOrderRepository orders,
    ISupplierPaymentRepository payments
) : CommandHandler<UpdatePurchaseOrderCommand, PurchaseOrderResponse>(uow, validator)
{
    protected override async Task<PurchaseOrderResponse> Execute(
        UpdatePurchaseOrderCommand request,
        CancellationToken ct
    )
    {
        var order =
            await orders.FindDetailByIdForUpdateAsync(request.PurchaseOrderId, ct)
            ?? throw new NotFoundException(
                $"Orden de compra con Id '{request.PurchaseOrderId}' no encontrada."
            );

        order.UpdateDetails(request.Notes, request.PaymentDueDate);

        return await PurchaseOrderResponseComposer.ComposeAsync(order, payments, ct);
    }
}
