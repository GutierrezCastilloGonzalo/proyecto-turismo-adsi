using Catalog.Application.Tags.Dtos;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Tags.Commands;

public sealed record UpdateTagCommand(Guid Id, string Name) : IRequest<TagResponse>;

public sealed class UpdateTagCommandValidator : AbstractValidator<UpdateTagCommand>
{
    public UpdateTagCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(2000);
    }
}

public sealed class UpdateTagCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateTagCommand> validator,
    ITagRepository tags,
    IEntityTranslationSync translationSync
) : CommandHandler<UpdateTagCommand, TagResponse>(uow, validator)
{
    protected override async Task<TagResponse> Execute(
        UpdateTagCommand request,
        CancellationToken ct
    )
    {
        var entity = await tags.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Tag con Id '{request.Id}' no encontrado.");

        // Sólo cambia el texto, que vive fuera de esta tabla; Touch marca UpdatedAt igual.
        entity.Touch();

        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Tag,
            entity.Id,
            TranslationFieldValues.NameOnly(request.Name),
            ct
        );

        return entity.ToResponse().WithText(request.Name.Trim());
    }
}
