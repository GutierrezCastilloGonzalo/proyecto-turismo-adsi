using Catalog.Application.Recommendations.Dtos;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;

namespace Catalog.Application.Recommendations.Commands;

public sealed record CreateRecommendationCommand(string Name) : IRequest<RecommendationResponse>;

public sealed class CreateRecommendationCommandValidator
    : AbstractValidator<CreateRecommendationCommand>
{
    public CreateRecommendationCommandValidator()
    {
        // 2000 es el ancho real de i18n.entity_translations.value, que es donde termina el texto.
        RuleFor(x => x.Name).NotEmpty().MaximumLength(2000);
    }
}

public sealed class CreateRecommendationCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateRecommendationCommand> validator,
    IRecommendationRepository recommendations,
    IEntityTranslationSync translationSync
) : CommandHandler<CreateRecommendationCommand, RecommendationResponse>(uow, validator)
{
    protected override async Task<RecommendationResponse> Execute(
        CreateRecommendationCommand request,
        CancellationToken ct
    )
    {
        var entity = Domain.Entities.Recommendation.Create();
        recommendations.Add(entity);

        // NameOnly, no NameDescription: el registry declara sólo 'name' para Recommendation, y
        // UpsertAdminLocaleAsync descarta en silencio cualquier campo no declarado.
        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Recommendation,
            entity.Id,
            TranslationFieldValues.NameOnly(request.Name),
            ct
        );

        return entity.ToResponse().WithText(request.Name.Trim());
    }
}
