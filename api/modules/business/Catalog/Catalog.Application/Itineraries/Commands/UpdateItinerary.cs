using Catalog.Application.Itineraries.Dtos;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.Services;
using MediatR;
using RichContent;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Itineraries.Commands;

public sealed record UpdateItineraryCommand(
    Guid TourId,
    Guid Id,
    int DayNumber,
    string Title,
    string? Description
) : IRequest<ItineraryResponse>;

public sealed class UpdateItineraryCommandValidator : AbstractValidator<UpdateItineraryCommand>
{
    public UpdateItineraryCommandValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.DayNumber)
            .GreaterThan(0)
            .WithMessage("El número de día debe ser mayor a cero.");
        RuleFor(x => x.Title).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Description).Custom(ValidateDescription);
    }

    // El sanitizador ya dice qué límite se pasó; se reusa ese texto en vez del genérico.
    private static void ValidateDescription(
        string? value,
        ValidationContext<UpdateItineraryCommand> context
    )
    {
        try
        {
            RichContentSanitizer.Sanitize(value);
        }
        catch (RichContentValidationException ex)
        {
            context.AddFailure(ex.Message);
        }
    }
}

/// <summary>
/// Cambiar el DayNumber es la forma de reordenar. No hay corrimiento automático de los días
/// siguientes: mover el día 3 al 5 cuando ya existe un día 5 da 409 y lo resuelve el admin.
/// </summary>
public sealed class UpdateItineraryCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateItineraryCommand> validator,
    IItineraryRepository itineraries,
    ITourRepository tours,
    IEntityTranslationSync translationSync
) : CommandHandler<UpdateItineraryCommand, ItineraryResponse>(uow, validator)
{
    protected override async Task<ItineraryResponse> Execute(
        UpdateItineraryCommand request,
        CancellationToken ct
    )
    {
        var entity = await itineraries.FindByIdAsync(request.Id, ct);
        if (entity is null || entity.TourId != request.TourId)
            throw new NotFoundException(
                $"Itinerario con Id '{request.Id}' no encontrado en el tour '{request.TourId}'."
            );

        // excludeId es el propio día: guardar sin cambiar el número no debe chocar consigo mismo.
        if (await itineraries.ExistsDayAsync(request.TourId, request.DayNumber, request.Id, ct))
            throw new ConflictException($"El tour ya tiene un día {request.DayNumber}.");

        // Reordenar (cambiar el número) tampoco puede sacar al día de la duración del tour.
        var tour =
            await tours.FindByIdAsync(request.TourId, ct)
            ?? throw new NotFoundException($"Tour con Id '{request.TourId}' no encontrado.");
        if (request.DayNumber > tour.Days)
            throw new ConflictException(
                $"El tour dura {tour.Days} día(s); no se puede mover el día a {request.DayNumber}."
            );

        var richDescription = RichContentSanitizer.Sanitize(request.Description);
        entity.Update(request.DayNumber);

        // Description vacía borra la fila existente: es el contrato declarado del sync.
        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Itinerary,
            entity.Id,
            TranslationFieldValues.TitleDescription(request.Title, richDescription.Html),
            ct
        );

        return entity.ToResponse().WithText(request.Title, richDescription.Html);
    }
}
