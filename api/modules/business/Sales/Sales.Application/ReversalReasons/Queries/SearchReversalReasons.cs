using MediatR;
using Microsoft.EntityFrameworkCore;
using Sales.Application.ReversalReasons.Dtos;
using Sales.Domain.Entities;
using Setup.Application.Common;

namespace Sales.Application.ReversalReasons.Queries;

public sealed record SearchReversalReasonsQuery(bool IncludeInactive = false)
    : IRequest<IReadOnlyList<ReversalReasonResponse>>;

public sealed class SearchReversalReasonsHandler(IUnitOfWork uow)
    : IRequestHandler<SearchReversalReasonsQuery, IReadOnlyList<ReversalReasonResponse>>
{
    public async Task<IReadOnlyList<ReversalReasonResponse>> Handle(
        SearchReversalReasonsQuery request,
        CancellationToken ct
    ) =>
        await uow.Query<ReversalReason>()
            .AsNoTracking()
            .Where(x => request.IncludeInactive || x.IsActive)
            .OrderBy(x => x.Name)
            .Select(x => new ReversalReasonResponse(
                x.Id,
                x.Name,
                x.IsActive,
                x.CreatedAt,
                x.UpdatedAt
            ))
            .ToListAsync(ct);
}
