using Billing.Application.Dtos;
using Billing.Domain.Entities;
using Billing.Domain.Repositories;
using FluentValidation;
using MediatR;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Billing.Application.PaymentHolders.Commands;

/// <summary>
/// Agrega un titular a una reserva. El primero lo crea sola la reserva al tener algo que cobrar;
/// este comando existe para repartir la deuda entre varios responsables.
/// </summary>
public sealed record CreatePaymentHolderCommand(
    Guid BookingId,
    string FullName,
    decimal AssignedAmount
) : IRequest<PaymentHolderResponse>;

public sealed class CreatePaymentHolderCommandValidator
    : AbstractValidator<CreatePaymentHolderCommand>
{
    public CreatePaymentHolderCommandValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(PaymentHolder.FullNameMaxLength);
        RuleFor(x => x.AssignedAmount).GreaterThan(0);
    }
}

public sealed class CreatePaymentHolderCommandHandler(
    IUnitOfWork uow,
    IValidator<CreatePaymentHolderCommand> validator,
    IBookingRepository bookings,
    IPaymentHolderRepository holders
) : CommandHandler<CreatePaymentHolderCommand, PaymentHolderResponse>(uow, validator)
{
    protected override async Task<PaymentHolderResponse> Execute(
        CreatePaymentHolderCommand request,
        CancellationToken ct
    )
    {
        var booking =
            await bookings.FindByIdAsync(request.BookingId, ct)
            ?? throw new NotFoundException($"Reserva con Id '{request.BookingId}' no encontrada.");

        await PaymentHolderPolicy.EnsureAssignmentFitsAsync(
            holders,
            booking,
            request.AssignedAmount,
            excludeHolderId: null,
            ct
        );

        var entity = new PaymentHolder(request.BookingId, request.FullName, request.AssignedAmount);
        holders.Add(entity);

        // Recién creado: todavía no se le cobró nada.
        return entity.ToResponse(paidAmount: 0m);
    }
}
