using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.TourImages.Commands;

public sealed record DeleteTourImageCommand(Guid TourId, Guid ImageId) : IRequest;

public sealed class DeleteTourImageCommandValidator : AbstractValidator<DeleteTourImageCommand>
{
    public DeleteTourImageCommandValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.ImageId).NotEmpty();
    }
}

/// <summary>
/// Borrado físico de la fila. El objeto del bucket lo recoge OrphanedFileCleanupInterceptor, que ve
/// la entidad como Deleted en este mismo save y encola su clave en el outbox: si la transacción
/// revierte, el archivo sigue ahí.
/// </summary>
public sealed class DeleteTourImageCommandHandler(
    IUnitOfWork uow,
    IValidator<DeleteTourImageCommand> validator,
    ITourImageRepository images,
    IEntityTranslationSync translationSync
) : CommandHandler<DeleteTourImageCommand>(uow, validator)
{
    protected override async Task Execute(DeleteTourImageCommand request, CancellationToken ct)
    {
        var entity = await images.FindByIdUnfilteredAsync(request.ImageId, ct);

        // La pertenencia se valida siempre: una imagen del tour A no se alcanza por la ruta del
        // tour B. Es la lección del commit 1dc8154.
        if (entity is null || entity.TourId != request.TourId)
            throw new NotFoundException(
                $"Imagen con Id '{request.ImageId}' no encontrada en el tour '{request.TourId}'."
            );

        var wasCover = entity.IsCover;

        // i18n.entity_translations es polimórfica: no hay FK ni cascada. Sin esto queda una fila
        // huérfana para siempre, en todos los locales.
        await translationSync.DeleteForEntityAsync(CatalogEntityTypes.TourImage, entity.Id, ct);
        images.Remove(entity);

        if (!wasCover)
            return;

        // Misma coreografía que el swap, por el mismo motivo: el índice parcial único se evalúa por
        // sentencia y EF no garantiza que el DELETE de la portada vieja salga antes del UPDATE de la
        // nueva. El flush intermedio ordena las dos sentencias sin salir de la transacción.
        await Uow.SaveChangesAsync(ct);

        var next = await images.FindNextCoverCandidateAsync(request.TourId, entity.Id, ct);
        // Null cuando era la única imagen: el tour queda sin portada, que es un estado válido.
        next?.MarkAsCover();
    }
}
