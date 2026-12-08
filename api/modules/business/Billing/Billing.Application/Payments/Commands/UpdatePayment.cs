using Billing.Application.Dtos;
using Billing.Domain.Entities;
using Billing.Domain.Repositories;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Billing.Application.Payments.Commands;

/// <summary>
/// Corrige un movimiento que sigue en verificación. La entidad bloquea editar uno ya resuelto: un
/// abono aprobado sólo se corrige con una devolución.
/// </summary>
public sealed record UpdatePaymentCommand(
    Guid PaymentId,
    decimal Amount,
    string Currency,
    decimal ExchangeRate,
    DateTimeOffset PaymentDate,
    string Method,
    string? Reference
) : IRequest<PaymentResponse>;

public sealed class UpdatePaymentCommandValidator : AbstractValidator<UpdatePaymentCommand>
{
    public UpdatePaymentCommandValidator()
    {
        RuleFor(x => x.PaymentId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Currency).NotEmpty().Length(Payment.CurrencyLength);
        RuleFor(x => x.ExchangeRate).GreaterThan(0);
        RuleFor(x => x.Method).NotEmpty();
        RuleFor(x => x.Reference).MaximumLength(Payment.ReferenceMaxLength);
    }
}

public sealed class UpdatePaymentCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdatePaymentCommand> validator,
    IPaymentRepository payments,
    IPaymentHolderRepository holders,
    IBookingRepository bookings,
    ICurrencyRepository currencies
) : CommandHandler<UpdatePaymentCommand, PaymentResponse>(uow, validator)
{
    protected override async Task<PaymentResponse> Execute(
        UpdatePaymentCommand request,
        CancellationToken ct
    )
    {
        var entity =
            await payments.FindByIdAsync(request.PaymentId, ct)
            ?? throw new NotFoundException($"Abono con Id '{request.PaymentId}' no encontrado.");

        var holder =
            await holders.FindByIdAsync(entity.PaymentHolderId, ct)
            ?? throw new NotFoundException(
                $"Titular con Id '{entity.PaymentHolderId}' no encontrado."
            );

        var booking =
            await bookings.FindByIdAsync(holder.BookingId, ct)
            ?? throw new NotFoundException($"Reserva con Id '{holder.BookingId}' no encontrada.");

        PaymentPolicy.EnsureBookingAcceptsPayments(booking);
        await PaymentPolicy.EnsureCurrencyExistsAsync(currencies, request.Currency, ct);

        // Una devolución no puede cambiar de moneda: hereda la del abono que revierte.
        if (
            entity.IsReversal
            && !string.Equals(
                request.Currency.Trim(),
                entity.Currency,
                StringComparison.OrdinalIgnoreCase
            )
        )
            throw new ConflictException(
                $"Una devolución mantiene la moneda del abono original ({entity.Currency})."
            );

        entity.Update(
            request.Amount,
            request.Currency,
            request.ExchangeRate,
            request.PaymentDate,
            PaymentPolicy.ParseMethod(request.Method),
            request.Reference
        );

        return entity.ToResponse();
    }
}
