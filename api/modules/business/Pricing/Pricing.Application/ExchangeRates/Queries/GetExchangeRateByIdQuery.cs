using MediatR;
using Pricing.Application.ExchangeRates.Dtos;
using Pricing.Domain.Repositories;
using Setup.Domain.Exceptions;

namespace Pricing.Application.ExchangeRates.Queries;

public sealed record GetExchangeRateByIdQuery(Guid Id) : IRequest<ExchangeRateResponse>;

public sealed class GetExchangeRateByIdQueryHandler(IExchangeRateRepository repository)
    : IRequestHandler<GetExchangeRateByIdQuery, ExchangeRateResponse>
{
    public async Task<ExchangeRateResponse> Handle(
        GetExchangeRateByIdQuery request,
        CancellationToken ct
    )
    {
        var entity = await repository.GetByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Tipo de cambio con Id '{request.Id}' no encontrado.");

        return entity.ToResponse();
    }
}
