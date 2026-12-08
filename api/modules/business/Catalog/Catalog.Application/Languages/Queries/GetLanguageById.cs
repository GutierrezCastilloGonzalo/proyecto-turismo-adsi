using Catalog.Application.Languages.Dtos;
using Catalog.Domain.Repositories;
using MediatR;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Languages.Queries;

public sealed record GetLanguageByIdQuery(Guid Id) : IRequest<LanguageResponse>;

public sealed class GetLanguageByIdQueryHandler(ILanguageRepository languages)
    : IRequestHandler<GetLanguageByIdQuery, LanguageResponse>
{
    public async Task<LanguageResponse> Handle(GetLanguageByIdQuery request, CancellationToken ct)
    {
        var entity = await languages.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Idioma con Id '{request.Id}' no encontrado.");

        return entity.ToResponse();
    }
}
