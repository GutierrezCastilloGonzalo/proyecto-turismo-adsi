using Catalog.Application.TourImages.Dtos;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Domain.Repositories;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.TourImages.Commands;

public sealed record ReorderTourImagesCommand(Guid TourId, IReadOnlyList<Guid> OrderedIds)
    : IRequest<List<TourImageResponse>>;

public sealed class ReorderTourImagesCommandValidator : AbstractValidator<ReorderTourImagesCommand>
{
    public ReorderTourImagesCommandValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.OrderedIds)
            .NotNull()
            .NotEmpty()
            .WithMessage("Hay que enviar el orden completo de las imágenes del tour.");
        RuleForEach(x => x.OrderedIds).NotEmpty();
    }
}

/// <summary>
/// Reasigna SortOrder = posición en la lista recibida. Un UPDATE por fila y sin ceremonia: el índice
/// de (TourId, SortOrder) NO es único, así que no hay flush intermedio que coreografiar.
/// <para>
/// El conjunto recibido tiene que ser <b>exactamente</b> el del tour: sin faltantes, sin ajenos y
/// sin repetidos. Un subconjunto dejaría huecos silenciosos en el orden y un id ajeno movería una
/// imagen de otro tour — la lección del commit 1dc8154.
/// </para>
/// <para>
/// Compone el alt por el repositorio de traducciones y no por ISender: CommandHandler prohíbe
/// ISender.Send dentro de un handler de escritura.
/// </para>
/// </summary>
public sealed class ReorderTourImagesCommandHandler(
    IUnitOfWork uow,
    IValidator<ReorderTourImagesCommand> validator,
    ITourImageRepository images,
    IEntityTranslationRepository translations
) : CommandHandler<ReorderTourImagesCommand, List<TourImageResponse>>(uow, validator)
{
    protected override async Task<List<TourImageResponse>> Execute(
        ReorderTourImagesCommand request,
        CancellationToken ct
    )
    {
        var entities = await images.FindTrackedByTourAsync(request.TourId, ct);
        if (entities.Count == 0)
            throw new NotFoundException($"El tour '{request.TourId}' no tiene imágenes.");

        var owned = entities.Select(x => x.Id).ToHashSet();
        var received = request.OrderedIds;

        if (
            received.Count != owned.Count
            || received.Distinct().Count() != received.Count
            || !received.All(owned.Contains)
        )
            throw new ConflictException("El orden recibido no coincide con las imágenes del tour.");

        var byId = entities.ToDictionary(x => x.Id);
        for (var position = 0; position < received.Count; position++)
            byId[received[position]].MoveTo(position);

        var ordered = received.Select(id => byId[id].ToResponse()).ToList();
        var texts = await TourImageTranslationComposer.LoadAsync(
            translations,
            ordered.Select(x => x.Id).ToList(),
            ct
        );

        return ordered.Select(item => item.Compose(texts)).ToList();
    }
}
