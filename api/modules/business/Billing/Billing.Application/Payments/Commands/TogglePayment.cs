using Billing.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Billing.Application.Payments.Commands;

/// <summary>
/// Archiva o reactiva un movimiento. Sirve para sacar del medio un abono cargado por error que
/// nunca se aprobó; un abono aprobado no se archiva, se devuelve.
/// </summary>
public sealed record TogglePaymentCommand(Guid PaymentId, bool IsActive) : IRequest;

public sealed class TogglePaymentCommandValidator : AbstractValidator<TogglePaymentCommand>
{
    public TogglePaymentCommandValidator() => RuleFor(x => x.PaymentId).NotEmpty();
}

public sealed class TogglePaymentCommandHandler(
    IUnitOfWork uow,
    IValidator<TogglePaymentCommand> validator,
    IPaymentRepository payments
) : CommandHandler<TogglePaymentCommand>(uow, validator)
{
    protected override async Task Execute(TogglePaymentCommand request, CancellationToken ct)
    {
        var entity =
            await payments.FindByIdUnfilteredAsync(request.PaymentId, ct)
            ?? throw new NotFoundException($"Abono con Id '{request.PaymentId}' no encontrado.");

        if (request.IsActive)
        {
            entity.Activate();
            return;
        }

        // Archivar un aprobado bajaría el saldo sin dejar constancia de por qué: para eso está la
        // devolución, que queda registrada con fecha, monto y comprobante.
        if (entity.CountsTowardsBalance)
            throw new ConflictException(
                "Este abono ya está aprobado y mueve el saldo. Registra una devolución en vez de archivarlo."
            );

        entity.Deactivate();
    }
}
