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

public sealed record CancelBookingCommand(Guid Id) : IRequest<BookingResponse>;

public sealed class CancelBookingValidator : AbstractValidator<CancelBookingCommand>
{
    public CancelBookingValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class CancelBookingHandler(
    IUnitOfWork uow,
    IValidator<CancelBookingCommand> validator,
    IBookingRepository bookings,
    IBookingItemRepository bookingItems,
    ICurrentUserContext currentUser
) : CommandHandler<CancelBookingCommand, BookingResponse>(uow, validator)
{
    protected override async Task<BookingResponse> Execute(
        CancelBookingCommand request,
        CancellationToken ct
    )
    {
        var entity = await bookings.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Reserva con Id '{request.Id}' no encontrada.");

        var from = entity.Status;
        entity.Cancel();

        if (currentUser.AccountId is { } accountId)
            uow.Add(
                BookingStatusTransition.Record(
                    entity.Id,
                    from,
                    entity.Status,
                    accountId,
                    detail: "Cancelación estándar."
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
