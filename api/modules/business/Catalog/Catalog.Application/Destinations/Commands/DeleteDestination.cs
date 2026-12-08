using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Destinations.Commands;

public sealed record DeleteDestinationCommand(Guid Id) : IRequest;

public sealed class DeleteDestinationCommandValidator : AbstractValidator<DeleteDestinationCommand>
{
    public DeleteDestinationCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeleteDestinationCommandHandler(
    IUnitOfWork uow,
    IValidator<DeleteDestinationCommand> validator,
    IDestinationRepository destinations,
    IEntityTranslationSync translationSync
) : CommandHandler<DeleteDestinationCommand>(uow, validator)
{
    protected override async Task Execute(DeleteDestinationCommand request, CancellationToken ct)
    {
        var entity = await destinations.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Destino con Id '{request.Id}' no encontrado.");

        // i18n.entity_translations es polimórfica: no hay FK ni cascada. Sin esto quedan filas
        // huérfanas para siempre, en todos los locales.
        await translationSync.DeleteForEntityAsync(CatalogEntityTypes.Destination, entity.Id, ct);
        destinations.Remove(entity);
    }
}
