using Catalog.Application.Currencies.Sync.Dtos.Mappers;
using Catalog.Application.Currencies.Sync.Dtos.Responses;
using Catalog.Domain.Repositories;
using MediatR;

namespace Catalog.Application.Currencies.Sync.Queries;

public sealed record GetCurrencyCatalogSyncStatusQuery : IRequest<CurrencyCatalogSyncRunResponse?>;

public sealed class GetCurrencyCatalogSyncStatusQueryHandler(ICurrencyCatalogSyncRunRepository runs)
    : IRequestHandler<GetCurrencyCatalogSyncStatusQuery, CurrencyCatalogSyncRunResponse?>
{
    public async Task<CurrencyCatalogSyncRunResponse?> Handle(
        GetCurrencyCatalogSyncStatusQuery request,
        CancellationToken ct
    )
    {
        var run = await runs.GetLatestAsync(ct);
        return run?.ToResponse();
    }
}
