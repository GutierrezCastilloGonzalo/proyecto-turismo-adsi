using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Services.Commands;

public sealed record DeleteServiceCommand(Guid Id) : IRequest;

public sealed class DeleteServiceCommandValidator : AbstractValidator<DeleteServiceCommand>
{
    public DeleteServiceCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeleteServiceCommandHandler(
    IUnitOfWork uow,
    IValidator<DeleteServiceCommand> validator,
    IServiceRepository services,
    IEntityTranslationSync translationSync
) : CommandHandler<DeleteServiceCommand>(uow, validator)
{
    protected override async Task Execute(DeleteServiceCommand request, CancellationToken ct)
    {
        var entity = await services.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Servicio con Id '{request.Id}' no encontrado.");

        // i18n.entity_translations es polimórfica: no hay FK ni cascada. Sin esto quedan filas
        // huérfanas para siempre, en todos los locales.
        await translationSync.DeleteForEntityAsync(CatalogEntityTypes.Service, entity.Id, ct);
        services.Remove(entity);
    }
}
