using IdentityLookup.Domain.Enums;
using IdentityLookup.Domain.Pagination;
using IdentityLookup.Domain.Repositories;
using MediatR;

namespace IdentityLookup.Application.Features.SunatContributors;

public class GetAllSunatContributorsQuery
    : PagedRequest,
        IRequest<PagedResponse<SunatContributorResponse>>
{
    public ContributorStatus? Status { get; set; }
    public ContributorCondition? Condition { get; set; }
    public string? Department { get; set; }
}

public class GetAllSunatContributorsQueryHandler(ISunatContributorCacheRepository repo)
    : IRequestHandler<GetAllSunatContributorsQuery, PagedResponse<SunatContributorResponse>>
{
    public Task<PagedResponse<SunatContributorResponse>> Handle(
        GetAllSunatContributorsQuery request,
        CancellationToken ct
    ) =>
        repo.FindManyPagedAsync(
            request,
            SunatContributorResponseMapper.ToResponse,
            filter: q =>
            {
                if (request.Status is not null)
                    q = q.Where(e => e.Status == request.Status);
                if (request.Condition is not null)
                    q = q.Where(e => e.Condition == request.Condition);
                if (!string.IsNullOrWhiteSpace(request.Department))
                    q = q.Where(e => e.Department == request.Department);
                return q;
            },
            ct: ct
        );
}
