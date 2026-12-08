using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using People.Domain.Repositories;
using Sales.Application.Bookings.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Commands;

/// <summary>
/// Name vacío vuelve al nombre automático armado con los tours de las líneas.
/// Sin `SellerId`: el vendedor se fija al crear y no se reasigna.
/// Cliente por XOR igual que al crear (existente o in-situ).
/// `PaxCount` revalida avisos sin tocar líneas.
/// </summary>
public sealed record UpdateBookingCommand(
    Guid Id,
    Guid? CustomerId,
    NewCustomerInput? NewCustomer,
    Guid LanguageId,
    Guid CurrencyId,
    int? PaxCount,
    string? Name,
    DateOnly? TravelDate
) : IRequest<BookingResponse>;

public sealed class UpdateBookingValidator : AbstractValidator<UpdateBookingCommand>
{
    public UpdateBookingValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x)
            .Must(x => x.CustomerId.HasValue != (x.NewCustomer is not null))
            .WithMessage("Indica un cliente existente o los datos del nuevo, no ambos ni ninguno.");
        RuleFor(x => x.LanguageId).NotEmpty();
        RuleFor(x => x.CurrencyId).NotEmpty();
        RuleFor(x => x.PaxCount)
            .GreaterThan(0)
            .When(x => x.PaxCount.HasValue)
            .WithMessage("El PAX debe ser mayor a 0.");
        RuleFor(x => x.NewCustomer!.FullName)
            .NotEmpty()
            .MaximumLength(255)
            .When(x => x.NewCustomer is not null)
            .WithMessage("El nombre completo es obligatorio.");
        RuleFor(x => x.NewCustomer!.Email)
            .EmailAddress()
            .When(x => x.NewCustomer?.Email is not null)
            .WithMessage("El correo no es válido.");
        RuleFor(x => x.Name)
            .MaximumLength(Booking.NameMaxLength)
            .WithMessage(
                $"El nombre del paquete no puede superar {Booking.NameMaxLength} caracteres."
            );
    }
}

public sealed class UpdateBookingHandler(
    IUnitOfWork uow,
    IValidator<UpdateBookingCommand> validator,
    IBookingRepository bookings,
    IBookingItemRepository bookingItems,
    ICustomerRepository customers,
    IPersonRepository persons,
    ILanguageRepository languages,
    ICurrencyRepository currencies
) : CommandHandler<UpdateBookingCommand, BookingResponse>(uow, validator)
{
    protected override async Task<BookingResponse> Execute(
        UpdateBookingCommand request,
        CancellationToken ct
    )
    {
        var entity = await bookings.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Reserva con Id '{request.Id}' no encontrada.");

        var customer = await BookingCustomerResolver.ResolveAsync(
            uow,
            persons,
            customers,
            request.CustomerId,
            request.NewCustomer,
            request.LanguageId,
            ct
        );

        var language = await languages.FindByIdAsync(request.LanguageId, ct);
        if (language is null)
            throw new NotFoundException($"Idioma con Id '{request.LanguageId}' no encontrado.");

        var currency = await currencies.FindByIdAsync(request.CurrencyId, ct);
        if (currency is null)
            throw new NotFoundException($"Moneda con Id '{request.CurrencyId}' no encontrada.");

        if (
            !string.Equals(entity.MainCurrency, currency.Code, StringComparison.Ordinal)
            && await bookingItems.CountByBookingIdAsync(entity.Id, ct) > 0
        )
            throw new ConflictException(
                "No se puede cambiar la moneda principal de una cotización con líneas ya cargadas."
            );

        entity.Update(customer.Id, request.LanguageId, currency.Code, request.TravelDate);

        var warnings = new List<BookingWarning>();
        if (request.PaxCount.HasValue)
            entity.SetPaxCount(request.PaxCount.Value);

        var items = await bookingItems.ListByBookingIdAsync(entity.Id, ct);
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            entity.ClearCustomName();
            BookingPackageRules.Refresh(entity, items);
        }
        else
        {
            entity.Rename(request.Name);
        }

        foreach (var itemId in entity.CheckPaxOverflows(items.Select(x => (x.Id, x.Quantity))))
        {
            var item = items.First(x => x.Id == itemId);
            warnings.Add(
                new BookingWarning(
                    "PAX_EXCEEDED",
                    $"«{item.TourName}» lleva {item.Quantity} pax y la cabecera {entity.PaxCount}."
                )
            );
        }

        return await BookingResponseComposer.ComposeAsync(
            entity,
            customer.Person?.DisplayName,
            entity.Seller?.Person?.DisplayName,
            language.Name,
            bookingItems,
            ct,
            warnings
        );
    }
}
