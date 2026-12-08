using I18n.Domain.Entities;
using I18n.Domain.Repositories;
using MediatR;
using Setup.Domain.Exceptions;

namespace I18n.Application.EntityTranslations;

public record GetEntityTranslationByIdQuery(Guid Id) : IRequest<EntityTranslationDetailResponse>;

public class GetEntityTranslationByIdQueryHandler(IEntityTranslationRepository repo)
    : IRequestHandler<GetEntityTranslationByIdQuery, EntityTranslationDetailResponse>
{
    public async Task<EntityTranslationDetailResponse> Handle(
        GetEntityTranslationByIdQuery request,
        CancellationToken ct
    )
    {
        var entity =
            await repo.FindByIdAsync(request.Id, ct)
            ?? throw NotFoundException.For<EntityTranslation>(request.Id);

        return entity.ToDetailResponse();
    }
}
