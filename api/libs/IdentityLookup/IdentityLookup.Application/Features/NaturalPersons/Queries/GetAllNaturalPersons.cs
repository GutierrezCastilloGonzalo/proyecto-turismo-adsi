using IdentityLookup.Domain.Pagination;
using IdentityLookup.Domain.Repositories;
using MediatR;

namespace IdentityLookup.Application.Features.NaturalPersons;

public class GetAllNaturalPersonsQuery
    : PagedRequest,
        IRequest<PagedResponse<ReniecCacheResponse>> { }

public class GetAllNaturalPersonsQueryHandler(INaturalPersonCacheRepository repo)
    : IRequestHandler<GetAllNaturalPersonsQuery, PagedResponse<ReniecCacheResponse>>
{
    public Task<PagedResponse<ReniecCacheResponse>> Handle(
        GetAllNaturalPersonsQuery request,
        CancellationToken ct
    ) => repo.FindManyPagedAsync(request, NaturalPersonResponseMapper.ToResponse, ct: ct);
}
