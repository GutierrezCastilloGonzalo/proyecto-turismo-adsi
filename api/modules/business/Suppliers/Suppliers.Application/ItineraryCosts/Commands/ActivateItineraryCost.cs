using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.ItineraryCosts.Commands;

public sealed record ActivateItineraryCostCommand(Guid Id) : IRequest;

public sealed class ActivateItineraryCostCommandValidator
    : AbstractValidator<ActivateItineraryCostCommand>
{
    public ActivateItineraryCostCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class ActivateItineraryCostCommandHandler(
    IUnitOfWork uow,
    IValidator<ActivateItineraryCostCommand> validator,
    IItineraryCostRepository itineraryCosts
) : CommandHandler<ActivateItineraryCostCommand>(uow, validator)
{
    protected override async Task Execute(
        ActivateItineraryCostCommand request,
        CancellationToken ct
    )
    {
        var entity = await itineraryCosts.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException(
                $"Costo de itinerario con Id '{request.Id}' no encontrado."
            );

        entity.Activate();
    }
}
