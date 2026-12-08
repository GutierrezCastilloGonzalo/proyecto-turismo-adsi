using Catalog.Application.TourCategories.Dtos;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;

namespace Catalog.Application.TourCategories.Commands;

public sealed record CreateTourCategoryCommand(string Name) : IRequest<TourCategoryResponse>;

public sealed class CreateTourCategoryCommandValidator
    : AbstractValidator<CreateTourCategoryCommand>
{
    public CreateTourCategoryCommandValidator()
    {
        // 2000 es el ancho real de i18n.entity_translations.value, que es donde termina el texto.
        RuleFor(x => x.Name).NotEmpty().MaximumLength(2000);
    }
}

public sealed class CreateTourCategoryCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateTourCategoryCommand> validator,
    ITourCategoryRepository tourCategories,
    IEntityTranslationSync translationSync
) : CommandHandler<CreateTourCategoryCommand, TourCategoryResponse>(uow, validator)
{
    protected override async Task<TourCategoryResponse> Execute(
        CreateTourCategoryCommand request,
        CancellationToken ct
    )
    {
        var entity = Domain.Entities.TourCategory.Create();
        tourCategories.Add(entity);

        // NameOnly, no NameDescription: el registry declara sólo 'name' para TourCategory, y
        // UpsertAdminLocaleAsync descarta en silencio cualquier campo no declarado.
        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.TourCategory,
            entity.Id,
            TranslationFieldValues.NameOnly(request.Name),
            ct
        );

        return entity.ToResponse().WithText(request.Name.Trim());
    }
}
