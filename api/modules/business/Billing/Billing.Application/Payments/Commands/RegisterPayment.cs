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
/// Registra un abono recibido. Nace en verificación: quien lo carga no es quien lo confirma contra
/// el banco.
/// </summary>
public sealed record RegisterPaymentCommand(
    Guid HolderId,
    decimal Amount,
    string Currency,
    decimal ExchangeRate,
    DateTimeOffset PaymentDate,
    string Method,
    string? Reference
) : IRequest<PaymentResponse>;

public sealed class RegisterPaymentCommandValidator : AbstractValidator<RegisterPaymentCommand>
{
    public RegisterPaymentCommandValidator()
    {
        RuleFor(x => x.HolderId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Currency).NotEmpty().Length(Payment.CurrencyLength);
        RuleFor(x => x.ExchangeRate).GreaterThan(0);
        RuleFor(x => x.Method).NotEmpty();
        RuleFor(x => x.Reference).MaximumLength(Payment.ReferenceMaxLength);
    }
}

public sealed class RegisterPaymentCommandHandler(
    IUnitOfWork uow,
    IValidator<RegisterPaymentCommand> validator,
    IPaymentHolderRepository holders,
    IPaymentRepository payments,
    IBookingRepository bookings,
    ICurrencyRepository currencies
) : CommandHandler<RegisterPaymentCommand, PaymentResponse>(uow, validator)
{
    protected override async Task<PaymentResponse> Execute(
        RegisterPaymentCommand request,
        CancellationToken ct
    )
    {
        var holder =
            await holders.FindByIdAsync(request.HolderId, ct)
            ?? throw new NotFoundException($"Titular con Id '{request.HolderId}' no encontrado.");

        var booking =
            await bookings.FindByIdAsync(holder.BookingId, ct)
            ?? throw new NotFoundException($"Reserva con Id '{holder.BookingId}' no encontrada.");

        PaymentPolicy.EnsureBookingAcceptsPayments(booking);
        await PaymentPolicy.EnsureCurrencyExistsAsync(currencies, request.Currency, ct);

        // El tipo de cambio de un abono en la moneda de la reserva sólo puede ser 1: cualquier otro
        // valor descuadraría el saldo sin que nadie lo note.
        var isSameCurrency = string.Equals(
            request.Currency.Trim(),
            booking.MainCurrency,
            StringComparison.OrdinalIgnoreCase
        );
        if (isSameCurrency && request.ExchangeRate != 1m)
            throw new ConflictException(
                $"El abono es en {booking.MainCurrency}, la misma moneda de la reserva: "
                    + "el tipo de cambio debe ser 1."
            );

        var entity = Payment.Register(
            holder.Id,
            request.Amount,
            request.Currency,
            request.ExchangeRate,
            request.PaymentDate,
            PaymentPolicy.ParseMethod(request.Method),
            request.Reference
        );
        payments.Add(entity);

        return entity.ToResponse();
    }
}
