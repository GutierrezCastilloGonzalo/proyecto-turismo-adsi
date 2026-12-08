using Catalog.Application.Tags.Dtos;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;

namespace Catalog.Application.Tags.Commands;

public sealed record CreateTagCommand(string Name) : IRequest<TagResponse>;

public sealed class CreateTagCommandValidator : AbstractValidator<CreateTagCommand>
{
    public CreateTagCommandValidator()
    {
        // 2000 es el ancho real de i18n.entity_translations.value, que es donde termina el texto.
        RuleFor(x => x.Name).NotEmpty().MaximumLength(2000);
    }
}

public sealed class CreateTagCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateTagCommand> validator,
    ITagRepository tags,
    IEntityTranslationSync translationSync
) : CommandHandler<CreateTagCommand, TagResponse>(uow, validator)
{
    protected override async Task<TagResponse> Execute(
        CreateTagCommand request,
        CancellationToken ct
    )
    {
        var entity = Domain.Entities.Tag.Create();
        tags.Add(entity);

        // NameOnly, no NameDescription: el registry declara sólo 'name' para Tag, y
        // UpsertAdminLocaleAsync descarta en silencio cualquier campo no declarado.
        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Tag,
            entity.Id,
            TranslationFieldValues.NameOnly(request.Name),
            ct
        );

        return entity.ToResponse().WithText(request.Name.Trim());
    }
}
