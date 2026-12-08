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
/// Revierte una confirmación: CONFIRMED→QUOTE con motivo + auditoría + cascada. La cascada de
/// cobros la ejecuta Billing vía evento (misma transacción); la de compras, Operations (Gonzalo).
/// Proceso tedioso a propósito: exige motivo de catálogo, detalle y código tipeado.
/// </summary>
public sealed record ReverseBookingConfirmationCommand(
    Guid Id,
    Guid ReasonId,
    string Detail,
    string ExpectedCode
) : IRequest<BookingResponse>;

public sealed class ReverseBookingConfirmationValidator
    : AbstractValidator<ReverseBookingConfirmationCommand>
{
    public ReverseBookingConfirmationValidator()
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

public sealed class ReverseBookingConfirmationHandler(
    IUnitOfWork uow,
    IValidator<ReverseBookingConfirmationCommand> validator,
    IBookingRepository bookings,
    IBookingItemRepository bookingItems,
    IReversalReasonRepository reasons,
    ICurrentUserContext currentUser
) : CommandHandler<ReverseBookingConfirmationCommand, BookingResponse>(uow, validator)
{
    protected override async Task<BookingResponse> Execute(
        ReverseBookingConfirmationCommand request,
        CancellationToken ct
    )
    {
        var entity = await bookings.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Reserva con Id '{request.Id}' no encontrada.");

        if (entity.Status != Booking.StatusConfirmed)
            throw new ConflictException("Solo se puede revertir una reserva confirmada.");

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
            throw new ConflictException("No se pudo identificar al usuario que revierte.");

        var transition = BookingStatusTransition.Record(
            entity.Id,
            entity.Status,
            Booking.StatusQuote,
            accountId,
            request.ReasonId,
            request.Detail,
            """{"from":"CONFIRMED","to":"QUOTE"}"""
        );
        uow.Add(transition);

        // Guardado intermedio en la misma transacción: el handler de Billing (pre-commit, durante
        // el SaveChanges final) necesita leer esta fila por query para enriquecer el snapshot.
        // Si algo falla después, el rollback la deshace igual.
        await uow.SaveChangesAsync(ct);

        entity.RevertToQuote(transition.Id);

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
