using FluentValidation;
using MediatR;
using Operations.Application.Incidents.Dtos;
using Operations.Domain.Entities;
using Operations.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Operations.Application.Incidents.Commands;

public sealed record UpdateIncidentStatusCommand(
    Guid Id,
    string Status,
    string? ActionTaken,
    decimal? IncidentCost,
    string? Currency
) : IRequest<IncidentResponse>;

public sealed class UpdateIncidentStatusCommandValidator
    : AbstractValidator<UpdateIncidentStatusCommand>
{
    public UpdateIncidentStatusCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Status)
            .Must(status => Incident.AllowedStatuses.Contains(status))
            .WithMessage(
                $"El estado debe ser uno de: {string.Join(", ", Incident.AllowedStatuses)}."
            );
        RuleFor(x => x.ActionTaken)
            .NotEmpty()
            .When(x =>
                x.Status == Incident.Statuses.Resolved || x.Status == Incident.Statuses.Closed
            )
            .WithMessage("Resolver o cerrar un incidente exige indicar la acción tomada.");
        RuleFor(x => x.IncidentCost).GreaterThanOrEqualTo(0).When(x => x.IncidentCost is not null);
    }
}

public sealed class UpdateIncidentStatusCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateIncidentStatusCommand> validator,
    IIncidentRepository incidents
) : CommandHandler<UpdateIncidentStatusCommand, IncidentResponse>(uow, validator)
{
    protected override async Task<IncidentResponse> Execute(
        UpdateIncidentStatusCommand request,
        CancellationToken ct
    )
    {
        var entity = await incidents.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Incidencia con Id '{request.Id}' no encontrada.");

        entity.ChangeStatus(
            request.Status,
            request.ActionTaken,
            request.IncidentCost,
            request.Currency
        );

        return entity.ToResponse();
    }
}
