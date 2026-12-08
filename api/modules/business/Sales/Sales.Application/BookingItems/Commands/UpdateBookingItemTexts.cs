using FluentValidation;
using MediatR;
using Sales.Application.BookingItems.Dtos;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.BookingItems.Commands;

/// <summary>
/// Edita los textos congelados de la línea (no toca el tour base) y marca la línea como
/// modificada. `null` = no tocar ese campo.
/// </summary>
public sealed record UpdateBookingItemTextsCommand(
    Guid BookingId,
    Guid Id,
    string? TourName,
    string? VariantLabel,
    IReadOnlyList<OptionalLabelInput>? OptionalLabels
) : IRequest<BookingItemResponse>;

public sealed record OptionalLabelInput(Guid TourAttributeValueId, string Label);

public sealed class UpdateBookingItemTextsValidator
    : AbstractValidator<UpdateBookingItemTextsCommand>
{
    public UpdateBookingItemTextsValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x)
            .Must(x =>
                x.TourName is not null
                || x.VariantLabel is not null
                || (x.OptionalLabels?.Count ?? 0) > 0
            )
            .WithMessage("Indica al menos un texto a editar.");
        RuleForEach(x => x.OptionalLabels!)
            .ChildRules(v =>
            {
                v.RuleFor(o => o.TourAttributeValueId).NotEmpty();
                v.RuleFor(o => o.Label).NotEmpty().MaximumLength(300);
            });
    }
}

public sealed class UpdateBookingItemTextsHandler(
    IUnitOfWork uow,
    IValidator<UpdateBookingItemTextsCommand> validator,
    IBookingItemRepository bookingItems,
    IBookingRepository bookings,
    IBookingItemValueRepository bookingItemValues
) : CommandHandler<UpdateBookingItemTextsCommand, BookingItemResponse>(uow, validator)
{
    protected override async Task<BookingItemResponse> Execute(
        UpdateBookingItemTextsCommand request,
        CancellationToken ct
    )
    {
        var entity = await bookingItems.FindByIdAsync(request.Id, ct);
        if (entity is null || entity.BookingId != request.BookingId)
            throw new NotFoundException($"Línea con Id '{request.Id}' no encontrada.");

        var booking = await bookings.FindByIdAsync(entity.BookingId, ct);
        if (booking is null)
            throw new NotFoundException($"Reserva con Id '{entity.BookingId}' no encontrada.");
        if (!booking.CanEdit)
            throw new ConflictException(
                "Solo se pueden editar líneas mientras la reserva esté en estado Cotización."
            );

        entity.SetTexts(request.TourName, request.VariantLabel);

        var labels = new List<string>();
        if (request.OptionalLabels?.Count > 0)
        {
            var values = await bookingItemValues.ListByItemAsync(entity.Id, ct);
            foreach (var input in request.OptionalLabels)
            {
                var value = values.FirstOrDefault(x =>
                    x.TourAttributeValueId == input.TourAttributeValueId
                );
                if (value is null)
                    throw new NotFoundException(
                        $"La línea no tiene el valor '{input.TourAttributeValueId}'."
                    );
                value.Rename(input.Label);
            }
            entity.MarkCustomized("etiquetas opcionales editadas");
            labels.AddRange(values.Select(x => x.ValueLabel));
        }

        return entity.ToResponse(optionalValues: labels);
    }
}
