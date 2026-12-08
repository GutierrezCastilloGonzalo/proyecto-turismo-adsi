using FluentValidation;
using I18n.Domain.Repositories;
using MediatR;

namespace I18n.Application.EntityTranslations;

public class GetEntityTranslationsByEntityIdsQuery
    : IRequest<IReadOnlyList<EntityTranslationResponse>>
{
    public required List<string> EntityTypes { get; set; }
    public required List<Guid> EntityIds { get; set; }
    public List<string>? Locales { get; set; }
    public List<string>? Fields { get; set; }
}

public class GetEntityTranslationsByEntityIdsQueryValidator
    : AbstractValidator<GetEntityTranslationsByEntityIdsQuery>
{
    public GetEntityTranslationsByEntityIdsQueryValidator()
    {
        RuleFor(x => x.EntityTypes).NotNull().NotEmpty();
        RuleForEach(x => x.EntityTypes).NotEmpty().MaximumLength(64);
        RuleFor(x => x.EntityIds).NotNull().NotEmpty();
        RuleForEach(x => x.EntityIds).NotEmpty();
    }
}

public class GetEntityTranslationsByEntityIdsQueryHandler(
    IEntityTranslationRepository repo,
    IValidator<GetEntityTranslationsByEntityIdsQuery> validator
) : IRequestHandler<GetEntityTranslationsByEntityIdsQuery, IReadOnlyList<EntityTranslationResponse>>
{
    public async Task<IReadOnlyList<EntityTranslationResponse>> Handle(
        GetEntityTranslationsByEntityIdsQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var ids = request.EntityIds.Distinct().ToList();
        var types = request
            .EntityTypes.Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim())
            .Distinct()
            .ToList();

        var items = await repo.FindForEntitiesAsync(types, ids, request.Locales, ct);

        if (request.Fields is { Count: > 0 })
        {
            var fields = request
                .Fields.Where(f => !string.IsNullOrWhiteSpace(f))
                .Select(f => f.Trim().ToLowerInvariant())
                .Distinct()
                .ToHashSet(StringComparer.Ordinal);

            if (fields.Count > 0)
                items = items.Where(e => fields.Contains(e.Field.ToLowerInvariant())).ToList();
        }

        return items.Select(EntityTranslationResponseMapper.ToResponse).ToList();
    }
}
