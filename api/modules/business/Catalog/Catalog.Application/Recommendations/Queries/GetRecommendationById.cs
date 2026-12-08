using Catalog.Application.Recommendations.Dtos;
using Catalog.Domain.Repositories;
using MediatR;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Recommendations.Queries;

public sealed record GetRecommendationByIdQuery(Guid Id) : IRequest<RecommendationResponse>;

public sealed class GetRecommendationByIdQueryHandler(
    IRecommendationRepository recommendations,
    ISender sender
) : IRequestHandler<GetRecommendationByIdQuery, RecommendationResponse>
{
    public async Task<RecommendationResponse> Handle(
        GetRecommendationByIdQuery request,
        CancellationToken ct
    )
    {
        var entity = await recommendations.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Recomendación con Id '{request.Id}' no encontrada.");

        var names = await RecommendationTranslationComposer.LoadAsync(sender, [entity.Id], ct);
        return entity.ToResponse().Compose(names);
    }
}
