using Catalog.Application.Itineraries.Dtos;
using Catalog.Domain.Entities;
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

public sealed record CreateItineraryCommand(
    Guid TourId,
    int DayNumber,
    string Title,
    string? Description
) : IRequest<ItineraryResponse>;

public sealed class CreateItineraryCommandValidator : AbstractValidator<CreateItineraryCommand>
{
    public CreateItineraryCommandValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.DayNumber)
            .GreaterThan(0)
            .WithMessage("El número de día debe ser mayor a cero.");
        // 2000 es el ancho real de i18n.entity_translations.value, que es donde termina el texto.
        RuleFor(x => x.Title).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Description).Custom(ValidateDescription);
    }

    // El sanitizador ya dice qué límite se pasó; se reusa ese texto en vez del genérico.
    private static void ValidateDescription(
        string? value,
        ValidationContext<CreateItineraryCommand> context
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

public sealed class CreateItineraryCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateItineraryCommand> validator,
    IItineraryRepository itineraries,
    ITourRepository tours,
    IEntityTranslationSync translationSync
) : CommandHandler<CreateItineraryCommand, ItineraryResponse>(uow, validator)
{
    protected override async Task<ItineraryResponse> Execute(
        CreateItineraryCommand request,
        CancellationToken ct
    )
    {
        var tour = await tours.FindByIdAsync(request.TourId, ct);
        if (tour is null)
            throw new NotFoundException($"Tour con Id '{request.TourId}' no encontrado.");

        // Repository<T>.Query() no aplica ningún filtro global, así que FindByIdAsync devuelve
        // tours archivados igual: la comprobación va explícita acá.
        if (!tour.IsActive)
            throw new ConflictException("No se pueden agregar días a un tour archivado.");

        // El índice único es el respaldo contra la carrera entre dos requests; el 409 amigable
        // sale de acá, como en CreateCurrency y CreateSupplierCategory.
        if (await itineraries.ExistsDayAsync(request.TourId, request.DayNumber, null, ct))
            throw new ConflictException($"El tour ya tiene un día {request.DayNumber}.");

        // El itinerario está acotado por la duración declarada del tour: no tiene sentido un
        // día 7 en un tour de 4 días.
        if (request.DayNumber > tour.Days)
            throw new ConflictException(
                $"El tour dura {tour.Days} día(s); no se puede crear el día {request.DayNumber}."
            );

        var richDescription = RichContentSanitizer.Sanitize(request.Description);
        var entity = new Itinerary(request.TourId, request.DayNumber);
        itineraries.Add(entity);

        // El Id ya existe (BaseEntity lo inicializa con Guid.NewGuid()), así que no hace falta
        // flush intermedio: el día y sus filas 'es' commitean juntos en la tx de CommandHandler.
        await translationSync.UpsertAdminLocaleAsync(
            CatalogEntityTypes.Itinerary,
            entity.Id,
            TranslationFieldValues.TitleDescription(request.Title, richDescription.Html),
            ct
        );

        return entity.ToResponse().WithText(request.Title, richDescription.Html);
    }
}
