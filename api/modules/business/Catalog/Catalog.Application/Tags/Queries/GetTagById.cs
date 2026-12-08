using Catalog.Application.Tags.Dtos;
using Catalog.Domain.Repositories;
using MediatR;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Tags.Queries;

public sealed record GetTagByIdQuery(Guid Id) : IRequest<TagResponse>;

public sealed class GetTagByIdQueryHandler(ITagRepository tags, ISender sender)
    : IRequestHandler<GetTagByIdQuery, TagResponse>
{
    public async Task<TagResponse> Handle(GetTagByIdQuery request, CancellationToken ct)
    {
        var entity = await tags.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Tag con Id '{request.Id}' no encontrado.");

        var names = await TagTranslationComposer.LoadAsync(sender, [entity.Id], ct);
        return entity.ToResponse().Compose(names);
    }
}
