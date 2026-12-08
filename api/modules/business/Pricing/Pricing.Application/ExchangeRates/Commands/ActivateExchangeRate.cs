using FluentValidation;
using MediatR;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.ExchangeRates.Commands;

public sealed record ActivateExchangeRateCommand(Guid Id) : IRequest;

public sealed class ActivateExchangeRateCommandValidator
    : AbstractValidator<ActivateExchangeRateCommand>
{
    public ActivateExchangeRateCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("El Id es obligatorio.");
    }
}

public sealed class ActivateExchangeRateCommandHandler(
    IUnitOfWork uow,
    IValidator<ActivateExchangeRateCommand> validator,
    IExchangeRateRepository repository
) : CommandHandler<ActivateExchangeRateCommand>(uow, validator)
{
    protected override async Task Execute(ActivateExchangeRateCommand request, CancellationToken ct)
    {
        var entity = await repository.GetByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Tipo de cambio con Id '{request.Id}' no encontrado.");

        entity.Activate();
    }
}
