using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Tags.Commands;

public sealed record DeleteTagCommand(Guid Id) : IRequest;

public sealed class DeleteTagCommandValidator : AbstractValidator<DeleteTagCommand>
{
    public DeleteTagCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeleteTagCommandHandler(
    IUnitOfWork uow,
    IValidator<DeleteTagCommand> validator,
    ITagRepository tags,
    IEntityTranslationSync translationSync
) : CommandHandler<DeleteTagCommand>(uow, validator)
{
    protected override async Task Execute(DeleteTagCommand request, CancellationToken ct)
    {
        var entity = await tags.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Tag con Id '{request.Id}' no encontrado.");

        // i18n.entity_translations es polimórfica: no hay FK ni cascada. Sin esto quedan filas
        // huérfanas para siempre, en todos los locales.
        await translationSync.DeleteForEntityAsync(CatalogEntityTypes.Tag, entity.Id, ct);
        tags.Remove(entity);
    }
}
