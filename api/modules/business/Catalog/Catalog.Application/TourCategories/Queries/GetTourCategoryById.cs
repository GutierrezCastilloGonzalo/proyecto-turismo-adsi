using Catalog.Application.TourCategories.Dtos;
using Catalog.Domain.Repositories;
using MediatR;
using Setup.Domain.Exceptions;

namespace Catalog.Application.TourCategories.Queries;

public sealed record GetTourCategoryByIdQuery(Guid Id) : IRequest<TourCategoryResponse>;

public sealed class GetTourCategoryByIdQueryHandler(
    ITourCategoryRepository tourCategories,
    ISender sender
) : IRequestHandler<GetTourCategoryByIdQuery, TourCategoryResponse>
{
    public async Task<TourCategoryResponse> Handle(
        GetTourCategoryByIdQuery request,
        CancellationToken ct
    )
    {
        var entity = await tourCategories.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Categoría con Id '{request.Id}' no encontrada.");

        var names = await TourCategoryTranslationComposer.LoadAsync(sender, [entity.Id], ct);
        return entity.ToResponse().Compose(names);
    }
}
