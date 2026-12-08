using IdentityLookup.Domain.Exceptions;
using IdentityLookup.Domain.Repositories;
using MediatR;

namespace IdentityLookup.Application.Features.SunatContributors;

public record GetSunatContributorByIdQuery(Guid Id) : IRequest<SunatContributorResponse>;

public class GetSunatContributorByIdQueryHandler(ISunatContributorCacheRepository repo)
    : IRequestHandler<GetSunatContributorByIdQuery, SunatContributorResponse>
{
    public async Task<SunatContributorResponse> Handle(
        GetSunatContributorByIdQuery request,
        CancellationToken ct
    )
    {
        var entity =
            await repo.FindByIdAsync(request.Id, ct)
            ?? throw NotFoundException.For<Domain.Entities.SunatContributorCache>(request.Id);

        return entity.ToResponse();
    }
}
