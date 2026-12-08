using System.Net;
using FluentValidation;
using MediatR;
using Operations.Application.Incidents.Dtos;
using Operations.Domain.Entities;
using Operations.Domain.Enums;
using Operations.Domain.Repositories;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Operations.Application.Incidents.Commands;

public sealed record CreateIncidentCommand(
    Guid BookingId,
    Guid? DepartureId,
    Guid? PassengerId,
    IncidentType IncidentType,
    string Description,
    decimal? IncidentCost,
    string? Currency,
    string? ResponsiblePerson
) : IRequest<IncidentResponse>;

public sealed class CreateIncidentCommandValidator : AbstractValidator<CreateIncidentCommand>
{
    public CreateIncidentCommandValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.IncidentType).IsInEnum();
        RuleFor(x => x.Description).NotEmpty().MaximumLength(Incident.DescriptionMaxLength);
        RuleFor(x => x.IncidentCost).GreaterThanOrEqualTo(0).When(x => x.IncidentCost is not null);
        RuleFor(x => x.Currency).Length(3).When(x => x.Currency is not null);
        RuleFor(x => x.DepartureId)
            .Null()
            .WithMessage(
                "Las salidas eliminadas ya no aceptan incidencias: reporte el incidente solo contra la reserva."
            );
    }
}

public sealed class CreateIncidentCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateIncidentCommand> validator,
    IIncidentRepository incidents,
    IBookingRepository bookings
) : CommandHandler<CreateIncidentCommand, IncidentResponse>(uow, validator)
{
    protected override async Task<IncidentResponse> Execute(
        CreateIncidentCommand request,
        CancellationToken ct
    )
    {
        var booking = await bookings.FindByIdAsync(request.BookingId, ct);
        if (booking is null)
            throw new NotFoundException($"Reserva con Id '{request.BookingId}' no encontrada.");

        // Las salidas fueron eliminadas del modelo: nunca dejarlo caer al FK.
        if (request.DepartureId is not null)
            throw new DomainException(
                "Las salidas eliminadas ya no aceptan incidencias: reporte el incidente solo contra la reserva.",
                HttpStatusCode.BadRequest
            );

        var entity = new Incident(
            request.BookingId,
            request.DepartureId,
            request.PassengerId,
            request.IncidentType,
            request.Description,
            request.IncidentCost,
            request.Currency,
            request.ResponsiblePerson
        );

        incidents.Add(entity);

        // No entity.ToResponse(): la entidad recién construida no trae cargada la navegación
        // Booking (privada, solo la puebla EF al leer) — se arma a mano con lo que ya tenemos.
        return new IncidentResponse(
            entity.Id,
            entity.BookingId,
            booking.Code,
            entity.DepartureId,
            entity.PassengerId,
            null,
            entity.IncidentType.ToString(),
            entity.Description,
            entity.IncidentDate,
            entity.Status,
            entity.ActionTaken,
            entity.IncidentCost,
            entity.Currency,
            entity.ResponsiblePerson,
            entity.CreatedAt,
            entity.UpdatedAt
        );
    }
}
