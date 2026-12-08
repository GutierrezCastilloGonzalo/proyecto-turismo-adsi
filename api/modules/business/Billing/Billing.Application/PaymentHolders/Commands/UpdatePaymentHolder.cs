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

public sealed record UpdatePaymentHolderCommand(
    Guid HolderId,
    string FullName,
    decimal AssignedAmount
) : IRequest<PaymentHolderResponse>;

public sealed class UpdatePaymentHolderCommandValidator
    : AbstractValidator<UpdatePaymentHolderCommand>
{
    public UpdatePaymentHolderCommandValidator()
    {
        RuleFor(x => x.HolderId).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(PaymentHolder.FullNameMaxLength);
        RuleFor(x => x.AssignedAmount).GreaterThan(0);
    }
}

public sealed class UpdatePaymentHolderCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdatePaymentHolderCommand> validator,
    IBookingRepository bookings,
    IPaymentHolderRepository holders,
    IPaymentRepository payments
) : CommandHandler<UpdatePaymentHolderCommand, PaymentHolderResponse>(uow, validator)
{
    protected override async Task<PaymentHolderResponse> Execute(
        UpdatePaymentHolderCommand request,
        CancellationToken ct
    )
    {
        var entity =
            await holders.FindByIdAsync(request.HolderId, ct)
            ?? throw new NotFoundException($"Titular con Id '{request.HolderId}' no encontrado.");

        var booking =
            await bookings.FindByIdAsync(entity.BookingId, ct)
            ?? throw new NotFoundException($"Reserva con Id '{entity.BookingId}' no encontrada.");

        await PaymentHolderPolicy.EnsureAssignmentFitsAsync(
            holders,
            booking,
            request.AssignedAmount,
            excludeHolderId: entity.Id,
            ct
        );

        // Bajarle el monto asignado por debajo de lo ya cobrado dejaría una deuda negativa que no
        // corresponde a ninguna devolución.
        var paid = await payments.SumApprovedAmountAsync(entity.Id, ct);
        if (request.AssignedAmount < paid)
            throw new ConflictException(
                $"A este titular ya se le cobraron {paid:N2} {booking.MainCurrency}. "
                    + "Registra una devolución antes de bajarle el monto asignado."
            );

        entity.Update(request.FullName, request.AssignedAmount);
        return entity.ToResponse(paid);
    }
}
