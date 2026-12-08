using Catalog.Application.Recommendations.Dtos;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Recommendations.Commands;

public sealed record UpdateRecommendationCommand(Guid Id, string Name)
    : IRequest<RecommendationResponse>;

public sealed class UpdateRecommendationCommandValidator
    : AbstractValidator<UpdateRecommendationCommand>
{
    public UpdateRecommendationCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(2000);
    }
}

public sealed class UpdateRecommendationCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateRecommendationCommand> validator,
    IRecommendationRepository recommendations,
    IEntityTranslationSync translationSync
) : CommandHandler<UpdateRecommendationCommand, RecommendationResponse>(uow, validator)
{
    protected override async Task<RecommendationResponse> Execute(
        UpdateRecommendationCommand request,
        CancellationToken ct
    )
    {
        var entity = await recommendations.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Recomendación con Id '{request.Id}' no encontrada.");

        // Sólo cambia el texto, que vive fuera de esta tabla; Touch marca UpdatedAt igual.
        entity.Touch();

        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Recommendation,
            entity.Id,
            TranslationFieldValues.NameOnly(request.Name),
            ct
        );

        return entity.ToResponse().WithText(request.Name.Trim());
    }
}
