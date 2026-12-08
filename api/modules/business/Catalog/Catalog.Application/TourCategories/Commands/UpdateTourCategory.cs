using Catalog.Application.TourCategories.Dtos;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.TourCategories.Commands;

public sealed record UpdateTourCategoryCommand(Guid Id, string Name)
    : IRequest<TourCategoryResponse>;

public sealed class UpdateTourCategoryCommandValidator
    : AbstractValidator<UpdateTourCategoryCommand>
{
    public UpdateTourCategoryCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(2000);
    }
}

public sealed class UpdateTourCategoryCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateTourCategoryCommand> validator,
    ITourCategoryRepository tourCategories,
    IEntityTranslationSync translationSync
) : CommandHandler<UpdateTourCategoryCommand, TourCategoryResponse>(uow, validator)
{
    protected override async Task<TourCategoryResponse> Execute(
        UpdateTourCategoryCommand request,
        CancellationToken ct
    )
    {
        var entity = await tourCategories.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Categoría con Id '{request.Id}' no encontrada.");

        // Sólo cambia el texto, que vive fuera de esta tabla; Touch marca UpdatedAt igual.
        entity.Touch();

        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.TourCategory,
            entity.Id,
            TranslationFieldValues.NameOnly(request.Name),
            ct
        );

        return entity.ToResponse().WithText(request.Name.Trim());
    }
}
