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

/// <summary>
/// Revive una cancelada: CANCELLED→QUOTE con motivo + auditoría. Lo anulado por la cancelación
/// no revive solo: titulares, pagos y líneas quedan como están y el asesor decide.
/// </summary>
public sealed record ReviveBookingCommand(
    Guid Id,
    Guid ReasonId,
    string Detail,
    string ExpectedCode
) : IRequest<BookingResponse>;

public sealed class ReviveBookingValidator : AbstractValidator<ReviveBookingCommand>
{
    public ReviveBookingValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.ReasonId).NotEmpty();
        RuleFor(x => x.Detail)
            .NotEmpty()
            .MaximumLength(BookingStatusTransition.DetailMaxLength)
            .WithMessage("El motivo detallado es obligatorio.");
        RuleFor(x => x.ExpectedCode)
            .NotEmpty()
            .WithMessage("Escribe el código de la reserva para confirmar.");
    }
}

public sealed class ReviveBookingHandler(
    IUnitOfWork uow,
    IValidator<ReviveBookingCommand> validator,
    IBookingRepository bookings,
    IBookingItemRepository bookingItems,
    IReversalReasonRepository reasons,
    ICurrentUserContext currentUser
) : CommandHandler<ReviveBookingCommand, BookingResponse>(uow, validator)
{
    protected override async Task<BookingResponse> Execute(
        ReviveBookingCommand request,
        CancellationToken ct
    )
    {
        var entity = await bookings.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Reserva con Id '{request.Id}' no encontrada.");

        if (entity.Status != Booking.StatusCancelled)
            throw new ConflictException("Solo se puede revivir una reserva cancelada.");

        if (
            !string.Equals(
                entity.Code.Trim(),
                request.ExpectedCode.Trim(),
                StringComparison.OrdinalIgnoreCase
            )
        )
            throw new ConflictException("El código escrito no coincide con el de la reserva.");

        var reason = await reasons.FindByIdAsync(request.ReasonId, ct);
        if (reason is null)
            throw new NotFoundException($"Motivo con Id '{request.ReasonId}' no encontrado.");

        if (currentUser.AccountId is not { } accountId)
            throw new ConflictException("No se pudo identificar al usuario que revive.");

        uow.Add(
            BookingStatusTransition.Record(
                entity.Id,
                entity.Status,
                Booking.StatusQuote,
                accountId,
                request.ReasonId,
                request.Detail
            )
        );

        entity.Revive();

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
