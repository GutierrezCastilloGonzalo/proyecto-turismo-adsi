using IdentityLookup.Domain.Exceptions;
using IdentityLookup.Domain.Repositories;
using MediatR;

namespace IdentityLookup.Application.Features.NaturalPersons;

public record GetNaturalPersonByIdQuery(Guid Id) : IRequest<ReniecCacheResponse>;

public class GetNaturalPersonByIdQueryHandler(INaturalPersonCacheRepository repo)
    : IRequestHandler<GetNaturalPersonByIdQuery, ReniecCacheResponse>
{
    public async Task<ReniecCacheResponse> Handle(
        GetNaturalPersonByIdQuery request,
        CancellationToken ct
    )
    {
        var entity =
            await repo.FindByIdAsync(request.Id, ct)
            ?? throw NotFoundException.For<Domain.Entities.NaturalPersonCache>(request.Id);

        return entity.ToResponse();
    }
}
