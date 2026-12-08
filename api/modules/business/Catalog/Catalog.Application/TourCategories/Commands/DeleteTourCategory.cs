using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.TourCategories.Commands;

public sealed record DeleteTourCategoryCommand(Guid Id) : IRequest;

public sealed class DeleteTourCategoryCommandValidator
    : AbstractValidator<DeleteTourCategoryCommand>
{
    public DeleteTourCategoryCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeleteTourCategoryCommandHandler(
    IUnitOfWork uow,
    IValidator<DeleteTourCategoryCommand> validator,
    ITourCategoryRepository tourCategories,
    IEntityTranslationSync translationSync
) : CommandHandler<DeleteTourCategoryCommand>(uow, validator)
{
    protected override async Task Execute(DeleteTourCategoryCommand request, CancellationToken ct)
    {
        var entity = await tourCategories.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Categoría con Id '{request.Id}' no encontrada.");

        // i18n.entity_translations es polimórfica: no hay FK ni cascada. Sin esto quedan filas
        // huérfanas para siempre, en todos los locales.
        await translationSync.DeleteForEntityAsync(CatalogEntityTypes.TourCategory, entity.Id, ct);
        tourCategories.Remove(entity);
    }
}
