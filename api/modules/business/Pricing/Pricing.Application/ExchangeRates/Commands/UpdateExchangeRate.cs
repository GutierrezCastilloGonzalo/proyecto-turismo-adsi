using FluentValidation;
using MediatR;
using Pricing.Application.ExchangeRates.Dtos;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.ExchangeRates.Commands;

public sealed record UpdateExchangeRateCommand(Guid Id, decimal BuyRate, decimal SellRate)
    : IRequest<ExchangeRateResponse>;

public sealed class UpdateExchangeRateCommandValidator
    : AbstractValidator<UpdateExchangeRateCommand>
{
    public UpdateExchangeRateCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("El Id es obligatorio.");
        RuleFor(x => x.BuyRate)
            .GreaterThan(0)
            .WithMessage("El tipo de cambio de compra debe ser mayor a 0.");
        RuleFor(x => x.SellRate)
            .GreaterThan(0)
            .WithMessage("El tipo de cambio de venta debe ser mayor a 0.");
    }
}

public sealed class UpdateExchangeRateCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateExchangeRateCommand> validator,
    IExchangeRateRepository repository
) : CommandHandler<UpdateExchangeRateCommand, ExchangeRateResponse>(uow, validator)
{
    protected override async Task<ExchangeRateResponse> Execute(
        UpdateExchangeRateCommand request,
        CancellationToken ct
    )
    {
        var entity = await repository.GetByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Tipo de cambio con Id '{request.Id}' no encontrado.");

        entity.Update(request.BuyRate, request.SellRate);
        return entity.ToResponse();
    }
}
