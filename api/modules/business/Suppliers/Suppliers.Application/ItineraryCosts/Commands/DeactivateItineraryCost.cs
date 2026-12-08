using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.ItineraryCosts.Commands;

public sealed record DeactivateItineraryCostCommand(Guid Id) : IRequest;

public sealed class DeactivateItineraryCostCommandValidator
    : AbstractValidator<DeactivateItineraryCostCommand>
{
    public DeactivateItineraryCostCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeactivateItineraryCostCommandHandler(
    IUnitOfWork uow,
    IValidator<DeactivateItineraryCostCommand> validator,
    IItineraryCostRepository itineraryCosts
) : CommandHandler<DeactivateItineraryCostCommand>(uow, validator)
{
    protected override async Task Execute(
        DeactivateItineraryCostCommand request,
        CancellationToken ct
    )
    {
        var entity = await itineraryCosts.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException(
                $"Costo de itinerario con Id '{request.Id}' no encontrado."
            );

        entity.Deactivate();
    }
}
