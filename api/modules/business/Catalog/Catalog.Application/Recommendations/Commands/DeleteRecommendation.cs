using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Recommendations.Commands;

public sealed record DeleteRecommendationCommand(Guid Id) : IRequest;

public sealed class DeleteRecommendationCommandValidator
    : AbstractValidator<DeleteRecommendationCommand>
{
    public DeleteRecommendationCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeleteRecommendationCommandHandler(
    IUnitOfWork uow,
    IValidator<DeleteRecommendationCommand> validator,
    IRecommendationRepository recommendations,
    IEntityTranslationSync translationSync
) : CommandHandler<DeleteRecommendationCommand>(uow, validator)
{
    protected override async Task Execute(DeleteRecommendationCommand request, CancellationToken ct)
    {
        var entity = await recommendations.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Recomendación con Id '{request.Id}' no encontrada.");

        // i18n.entity_translations es polimórfica: no hay FK ni cascada. Sin esto quedan filas
        // huérfanas para siempre, en todos los locales.
        await translationSync.DeleteForEntityAsync(
            CatalogEntityTypes.Recommendation,
            entity.Id,
            ct
        );
        recommendations.Remove(entity);
    }
}
