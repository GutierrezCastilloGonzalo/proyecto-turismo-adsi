using I18n.Domain.Repositories;
using MediatR;
using Setup.Domain.Pagination;

namespace I18n.Application.EntityTranslations;

public class GetAllEntityTranslationsQuery
    : PagedRequest,
        IRequest<PagedResponse<EntityTranslationResponse>>
{
    public List<string>? EntityTypes { get; set; }
    public List<Guid>? EntityIds { get; set; }
    public List<string>? Locales { get; set; }
    public List<string>? Fields { get; set; }
}

public class GetAllEntityTranslationsQueryHandler(IEntityTranslationRepository repo)
    : IRequestHandler<GetAllEntityTranslationsQuery, PagedResponse<EntityTranslationResponse>>
{
    public Task<PagedResponse<EntityTranslationResponse>> Handle(
        GetAllEntityTranslationsQuery request,
        CancellationToken ct
    ) =>
        repo.FindManyPagedAsync(
            request,
            EntityTranslationResponseMapper.ToResponse,
            filter: q =>
            {
                if (request.EntityTypes is { Count: > 0 })
                {
                    var types = request
                        .EntityTypes.Where(t => !string.IsNullOrWhiteSpace(t))
                        .Select(t => t.Trim())
                        .Distinct()
                        .ToList();
                    if (types.Count > 0)
                        q = q.Where(e => types.Contains(e.EntityType));
                }

                if (request.EntityIds is { Count: > 0 })
                    q = q.Where(e => request.EntityIds.Contains(e.EntityId));

                if (request.Locales is { Count: > 0 })
                {
                    var locales = request
                        .Locales.Where(l => !string.IsNullOrWhiteSpace(l))
                        .Select(l => l.Trim().ToLower())
                        .Distinct()
                        .ToList();
                    if (locales.Count > 0)
                        q = q.Where(e => locales.Contains(e.Locale.ToLower()));
                }

                if (request.Fields is { Count: > 0 })
                {
                    var fields = request
                        .Fields.Where(f => !string.IsNullOrWhiteSpace(f))
                        .Select(f => f.Trim().ToLower())
                        .Distinct()
                        .ToList();
                    if (fields.Count > 0)
                        q = q.Where(e => fields.Contains(e.Field.ToLower()));
                }

                return q;
            },
            ct: ct
        );
}
