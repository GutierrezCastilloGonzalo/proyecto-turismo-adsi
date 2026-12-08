using FluentValidation;
using MediatR;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.ExchangeRates.Commands;

public sealed record DeactivateExchangeRateCommand(Guid Id) : IRequest;

public sealed class DeactivateExchangeRateCommandValidator
    : AbstractValidator<DeactivateExchangeRateCommand>
{
    public DeactivateExchangeRateCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("El Id es obligatorio.");
    }
}

public sealed class DeactivateExchangeRateCommandHandler(
    IUnitOfWork uow,
    IValidator<DeactivateExchangeRateCommand> validator,
    IExchangeRateRepository repository
) : CommandHandler<DeactivateExchangeRateCommand>(uow, validator)
{
    protected override async Task Execute(
        DeactivateExchangeRateCommand request,
        CancellationToken ct
    )
    {
        var entity = await repository.GetByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Tipo de cambio con Id '{request.Id}' no encontrado.");

        entity.Deactivate();
    }
}
