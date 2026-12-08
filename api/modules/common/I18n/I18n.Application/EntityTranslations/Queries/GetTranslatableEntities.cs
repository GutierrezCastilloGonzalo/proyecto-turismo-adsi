using I18n.Domain.Translatable;
using MediatR;

namespace I18n.Application.EntityTranslations;

/// <summary>Devuelve el registry de entidades traducibles para que el admin arme el formulario.</summary>
public record GetTranslatableEntitiesQuery : IRequest<IReadOnlyList<TranslatableEntityResponse>>;

public class GetTranslatableEntitiesQueryHandler
    : IRequestHandler<GetTranslatableEntitiesQuery, IReadOnlyList<TranslatableEntityResponse>>
{
    public Task<IReadOnlyList<TranslatableEntityResponse>> Handle(
        GetTranslatableEntitiesQuery request,
        CancellationToken ct
    ) =>
        Task.FromResult<IReadOnlyList<TranslatableEntityResponse>>(
            TranslatableRegistry
                .All.Select(EntityTranslationResponseMapper.ToRegistryResponse)
                .ToList()
        );
}
