using Catalog.Application.TourImages.Dtos;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.TourImages.Commands;

public sealed record SetTourImageCoverCommand(Guid TourId, Guid ImageId)
    : IRequest<TourImageResponse>;

public sealed class SetTourImageCoverCommandValidator : AbstractValidator<SetTourImageCoverCommand>
{
    public SetTourImageCoverCommandValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.ImageId).NotEmpty();
    }
}

/// <summary>
/// Mueve la portada del tour. La respuesta no compone el alt: el admin ya lo tiene en la lista que
/// está mostrando, y traerlo obligaría a una lectura de i18n que este comando no necesita.
/// </summary>
public sealed class SetTourImageCoverCommandHandler(
    IUnitOfWork uow,
    IValidator<SetTourImageCoverCommand> validator,
    ITourImageRepository images
) : CommandHandler<SetTourImageCoverCommand, TourImageResponse>(uow, validator)
{
    protected override async Task<TourImageResponse> Execute(
        SetTourImageCoverCommand request,
        CancellationToken ct
    )
    {
        var target = await images.FindByIdUnfilteredAsync(request.ImageId, ct);

        // La pertenencia se valida siempre: una imagen del tour A no se alcanza por la ruta del
        // tour B. Es la lección del commit 1dc8154.
        if (target is null || target.TourId != request.TourId)
            throw new NotFoundException(
                $"Imagen con Id '{request.ImageId}' no encontrada en el tour '{request.TourId}'."
            );

        // Idempotente: pedir la portada sobre la que ya lo es no cambia nada.
        if (target.IsCover)
            return target.ToResponse();

        var current = await images.GetCoverAsync(request.TourId, ct);
        if (current is not null)
        {
            current.ClearCover();

            // Flush intermedio, no commit: sigue dentro de la transacción que abrió Handle y se
            // revierte entera si algo falla. Es obligatorio porque el índice parcial único de
            // IsCover se evalúa por sentencia, y EF ordena los UPDATE de un batch por orden de
            // rastreo de las entidades, no por orden de mutación: el target se carga primero, así
            // que tomaría la marca antes de que la portada anterior la suelte y Postgres devolvería
            // un 23505 crudo. Mismo caso que SetDefaultLanguage.
            await Uow.SaveChangesAsync(ct);
        }

        target.MarkAsCover();
        return target.ToResponse();
    }
}
