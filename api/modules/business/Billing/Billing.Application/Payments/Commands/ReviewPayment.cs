using Billing.Application.Dtos;
using Billing.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Billing.Application.Payments.Commands;

/// <summary>
/// Aprueba o rechaza un movimiento en verificación. Va detrás de un permiso propio
/// (<c>Payment:ChangeStatus</c>) para que quien cobra no valide su propio cobro.
/// </summary>
public sealed record ReviewPaymentCommand(Guid PaymentId, bool Approve) : IRequest<PaymentResponse>;

public sealed class ReviewPaymentCommandValidator : AbstractValidator<ReviewPaymentCommand>
{
    public ReviewPaymentCommandValidator() => RuleFor(x => x.PaymentId).NotEmpty();
}

public sealed class ReviewPaymentCommandHandler(
    IUnitOfWork uow,
    IValidator<ReviewPaymentCommand> validator,
    IPaymentRepository payments,
    IPaymentHolderRepository holders
) : CommandHandler<ReviewPaymentCommand, PaymentResponse>(uow, validator)
{
    protected override async Task<PaymentResponse> Execute(
        ReviewPaymentCommand request,
        CancellationToken ct
    )
    {
        var entity =
            await payments.FindByIdAsync(request.PaymentId, ct)
            ?? throw new NotFoundException($"Abono con Id '{request.PaymentId}' no encontrado.");

        if (!request.Approve)
        {
            entity.Reject();
            return entity.ToResponse();
        }

        var holder =
            await holders.FindByIdAsync(entity.PaymentHolderId, ct)
            ?? throw new NotFoundException(
                $"Titular con Id '{entity.PaymentHolderId}' no encontrado."
            );

        // Una devolución siempre baja el saldo, así que nunca puede excederlo: sólo se controla el
        // sobrepago cuando el movimiento suma.
        if (!entity.IsReversal)
        {
            var alreadyPaid = await payments.SumApprovedAmountAsync(holder.Id, ct);
            PaymentPolicy.EnsureApprovalFitsAssignment(
                alreadyPaid,
                entity.ConvertedAmount,
                holder.AssignedAmount,
                entity.Currency
            );
        }

        // La exigencia de comprobante para tarjeta y transferencia la impone la entidad.
        entity.Approve();
        return entity.ToResponse();
    }
}
