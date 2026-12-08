using FluentValidation;
using MediatR;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.ExchangeRates.Commands;

public sealed record DeleteExchangeRateCommand(Guid Id) : IRequest;

public sealed class DeleteExchangeRateCommandValidator
    : AbstractValidator<DeleteExchangeRateCommand>
{
    public DeleteExchangeRateCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("El Id es obligatorio.");
    }
}

public sealed class DeleteExchangeRateCommandHandler(
    IUnitOfWork uow,
    IValidator<DeleteExchangeRateCommand> validator,
    IExchangeRateRepository repository
) : CommandHandler<DeleteExchangeRateCommand>(uow, validator)
{
    protected override async Task Execute(DeleteExchangeRateCommand request, CancellationToken ct)
    {
        var entity = await repository.GetByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Tipo de cambio con Id '{request.Id}' no encontrado.");

        repository.Remove(entity);
    }
}
