using Catalog.Application.TourImages.Dtos;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.TourImages.Commands;

public sealed record UpdateTourImageAltTextCommand(Guid TourId, Guid ImageId, string? AltText)
    : IRequest<TourImageResponse>;

public sealed class UpdateTourImageAltTextCommandValidator
    : AbstractValidator<UpdateTourImageAltTextCommand>
{
    public UpdateTourImageAltTextCommandValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.ImageId).NotEmpty();
        // 2000 es el ancho real de i18n.entity_translations.value. Null es válido: borra la fila.
        RuleFor(x => x.AltText).MaximumLength(2000);
    }
}

/// <summary>
/// Lo único editable de una imagen es su alt. Sustituir el archivo conservando posición y portada
/// está fuera de alcance: reemplazar es borrar y subir.
/// </summary>
public sealed class UpdateTourImageAltTextCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateTourImageAltTextCommand> validator,
    ITourImageRepository images,
    IEntityTranslationSync translationSync
) : CommandHandler<UpdateTourImageAltTextCommand, TourImageResponse>(uow, validator)
{
    protected override async Task<TourImageResponse> Execute(
        UpdateTourImageAltTextCommand request,
        CancellationToken ct
    )
    {
        var entity = await images.FindByIdUnfilteredAsync(request.ImageId, ct);

        // La pertenencia se valida siempre: una imagen del tour A no se alcanza por la ruta del
        // tour B. Es la lección del commit 1dc8154.
        if (entity is null || entity.TourId != request.TourId)
            throw new NotFoundException(
                $"Imagen con Id '{request.ImageId}' no encontrada en el tour '{request.TourId}'."
            );

        // Un alt vacío borra la fila existente: es el contrato declarado del sync.
        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.TourImage,
            entity.Id,
            TranslationFieldValues.AltText(request.AltText),
            ct
        );

        return entity.ToResponse().WithAltText(request.AltText);
    }
}
