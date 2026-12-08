using Catalog.Application.Currencies.Dtos;
using Catalog.Domain.Repositories;
using MediatR;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Currencies.Queries;

public sealed record GetCurrencyByIdQuery(Guid Id) : IRequest<CurrencyResponse>;

public sealed class GetCurrencyByIdQueryHandler(ICurrencyRepository currencies, ISender sender)
    : IRequestHandler<GetCurrencyByIdQuery, CurrencyResponse>
{
    public async Task<CurrencyResponse> Handle(GetCurrencyByIdQuery request, CancellationToken ct)
    {
        var entity = await currencies.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Moneda con Id '{request.Id}' no encontrada.");

        var names = await CurrencyTranslationComposer.LoadAsync(sender, [entity.Id], ct);
        return entity.ToResponse().Compose(names);
    }
}
