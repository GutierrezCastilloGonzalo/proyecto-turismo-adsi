using Billing.Application.Dtos;
using Billing.Domain.Entities;
using Billing.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Billing.Application.Payments.Commands;

/// <summary>
/// Devuelve total o parcialmente un abono aprobado. Crea un movimiento en contra en vez de tocar el
/// original: así el estado de cuenta sigue mostrando qué entró y qué salió, con fecha y motivo.
/// La devolución también pasa por verificación antes de mover el saldo.
/// </summary>
public sealed record RefundPaymentCommand(
    Guid PaymentId,
    decimal Amount,
    decimal ExchangeRate,
    DateTimeOffset PaymentDate,
    string Method,
    string? Reference
) : IRequest<PaymentResponse>;

public sealed class RefundPaymentCommandValidator : AbstractValidator<RefundPaymentCommand>
{
    public RefundPaymentCommandValidator()
    {
        RuleFor(x => x.PaymentId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.ExchangeRate).GreaterThan(0);
        RuleFor(x => x.Method).NotEmpty();
        RuleFor(x => x.Reference).MaximumLength(Payment.ReferenceMaxLength);
    }
}

public sealed class RefundPaymentCommandHandler(
    IUnitOfWork uow,
    IValidator<RefundPaymentCommand> validator,
    IPaymentRepository payments
) : CommandHandler<RefundPaymentCommand, PaymentResponse>(uow, validator)
{
    protected override async Task<PaymentResponse> Execute(
        RefundPaymentCommand request,
        CancellationToken ct
    )
    {
        var original =
            await payments.FindByIdAsync(request.PaymentId, ct)
            ?? throw new NotFoundException($"Abono con Id '{request.PaymentId}' no encontrado.");

        // Devolver dos veces el mismo abono lo dejaría en negativo. Se suma lo ya devuelto y se
        // compara contra lo que entró.
        var siblings = await payments.ListByHolderAsync(original.PaymentHolderId, ct);
        var alreadyRefunded = siblings
            .Where(x => x.ReversesPaymentId == original.Id && x.IsActive)
            .Sum(x => x.ConvertedAmount);

        var reversal = Payment.Reverse(
            original,
            request.Amount,
            request.ExchangeRate,
            request.PaymentDate,
            PaymentPolicy.ParseMethod(request.Method),
            request.Reference
        );

        if (alreadyRefunded + reversal.ConvertedAmount > original.ConvertedAmount)
            throw new ConflictException(
                $"De este abono ya se devolvieron {alreadyRefunded:N2} de {original.ConvertedAmount:N2}. "
                    + "La devolución no puede superar lo que queda."
            );

        payments.Add(reversal);
        return reversal.ToResponse();
    }
}
