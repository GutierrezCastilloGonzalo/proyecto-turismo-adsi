using Catalog.Application.Currencies.Sync.Dtos.Mappers;
using Catalog.Application.Currencies.Sync.Dtos.Responses;
using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Domain.Pagination;

namespace Catalog.Application.Currencies.Sync.Queries;

public sealed class GetCurrencyCatalogSyncRunsQuery
    : PagedRequest,
        IRequest<PagedResponse<CurrencyCatalogSyncRunResponse>>;

public sealed class GetCurrencyCatalogSyncRunsQueryValidator
    : AbstractValidator<GetCurrencyCatalogSyncRunsQuery>;

public sealed class GetCurrencyCatalogSyncRunsQueryHandler(
    ICurrencyCatalogSyncRunRepository runs,
    IValidator<GetCurrencyCatalogSyncRunsQuery> validator
) : IRequestHandler<GetCurrencyCatalogSyncRunsQuery, PagedResponse<CurrencyCatalogSyncRunResponse>>
{
    public async Task<PagedResponse<CurrencyCatalogSyncRunResponse>> Handle(
        GetCurrencyCatalogSyncRunsQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return await runs.FindManyPagedAsync(request, RunResponseMapper, ct: ct);
    }

    private static CurrencyCatalogSyncRunResponse RunResponseMapper(
        CurrencyCatalogSyncRun entity
    ) => entity.ToResponse();
}
