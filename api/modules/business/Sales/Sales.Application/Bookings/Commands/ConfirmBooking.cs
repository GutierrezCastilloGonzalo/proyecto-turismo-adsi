using FluentValidation;
using MediatR;
using Sales.Application.Bookings.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Context;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Commands;

public sealed record ConfirmBookingCommand(Guid Id) : IRequest<BookingResponse>;

public sealed class ConfirmBookingValidator : AbstractValidator<ConfirmBookingCommand>
{
    public ConfirmBookingValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class ConfirmBookingHandler(
    IUnitOfWork uow,
    IValidator<ConfirmBookingCommand> validator,
    IBookingRepository bookings,
    IBookingItemRepository bookingItems,
    ICurrentUserContext currentUser
) : CommandHandler<ConfirmBookingCommand, BookingResponse>(uow, validator)
{
    protected override async Task<BookingResponse> Execute(
        ConfirmBookingCommand request,
        CancellationToken ct
    )
    {
        var entity = await bookings.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Reserva con Id '{request.Id}' no encontrada.");

        // La fecha y la línea de tour los exige el agregado; acá sólo se mira si hay tour, porque
        // las líneas no se cargan con la cabecera.
        var items = await bookingItems.ListByBookingIdAsync(entity.Id, ct);
        var from = entity.Status;
        entity.Confirm(hasTourLine: items.Any(x => x.IsTourLine));

        if (currentUser.AccountId is { } accountId)
            uow.Add(
                BookingStatusTransition.Record(
                    entity.Id,
                    from,
                    entity.Status,
                    accountId,
                    detail: "Confirmación estándar."
                )
            );

        return await BookingResponseComposer.ComposeAsync(
            entity,
            entity.Customer?.Person?.DisplayName,
            entity.Seller?.Person?.DisplayName,
            entity.Language?.Name ?? string.Empty,
            bookingItems,
            ct
        );
    }
}
