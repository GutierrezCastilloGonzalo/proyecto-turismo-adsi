using Billing.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Billing.Application.PaymentHolders.Commands;

/// <summary>
/// Archiva o reactiva un titular. Archivado deja de contar para el reparto de la deuda, pero sus
/// abonos siguen existiendo: el histórico de lo que entró no se toca.
/// </summary>
public sealed record TogglePaymentHolderCommand(Guid HolderId, bool IsActive) : IRequest;

public sealed class TogglePaymentHolderCommandValidator
    : AbstractValidator<TogglePaymentHolderCommand>
{
    public TogglePaymentHolderCommandValidator() => RuleFor(x => x.HolderId).NotEmpty();
}

public sealed class TogglePaymentHolderCommandHandler(
    IUnitOfWork uow,
    IValidator<TogglePaymentHolderCommand> validator,
    IPaymentHolderRepository holders,
    IPaymentRepository payments
) : CommandHandler<TogglePaymentHolderCommand>(uow, validator)
{
    protected override async Task Execute(TogglePaymentHolderCommand request, CancellationToken ct)
    {
        var entity =
            await holders.FindByIdUnfilteredAsync(request.HolderId, ct)
            ?? throw new NotFoundException($"Titular con Id '{request.HolderId}' no encontrado.");

        if (request.IsActive)
        {
            entity.Activate();
            return;
        }

        // Archivar un titular con plata cobrada escondería un cobro real del estado de cuenta.
        var paid = await payments.SumApprovedAmountAsync(entity.Id, ct);
        if (paid != 0)
            throw new ConflictException(
                $"Este titular tiene {paid:N2} cobrados. Registra las devoluciones antes de archivarlo."
            );

        entity.Deactivate();
    }
}
