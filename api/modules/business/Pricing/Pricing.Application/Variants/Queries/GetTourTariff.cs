using Catalog.Domain.Repositories;
using MediatR;
using Pricing.Application.Variants.Dtos;
using Pricing.Domain.Repositories;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Variants.Queries;

public sealed record GetTourTariffQuery(Guid TourId) : IRequest<TourTariffResponse>;

public sealed class GetTourTariffQueryHandler(
    ITourTariffRepository tariffs,
    ICurrencyRepository currencies
) : IRequestHandler<GetTourTariffQuery, TourTariffResponse>
{
    public async Task<TourTariffResponse> Handle(GetTourTariffQuery request, CancellationToken ct)
    {
        var tariff = await tariffs.GetByTourIdAsync(request.TourId, ct);
        if (tariff is null)
            throw new NotFoundException(
                $"El tour '{request.TourId}' no tiene tarifario configurado."
            );

        var currency = await currencies.FindByIdAsync(tariff.CurrencyId, ct);
        return tariff.ToResponse(currency?.Code ?? string.Empty);
    }
}
