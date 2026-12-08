using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.ItineraryCosts.Commands;

public sealed record DeleteItineraryCostCommand(Guid Id) : IRequest;

public sealed class DeleteItineraryCostCommandValidator
    : AbstractValidator<DeleteItineraryCostCommand>
{
    public DeleteItineraryCostCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeleteItineraryCostCommandHandler(
    IUnitOfWork uow,
    IValidator<DeleteItineraryCostCommand> validator,
    IItineraryCostRepository itineraryCosts
) : CommandHandler<DeleteItineraryCostCommand>(uow, validator)
{
    protected override async Task Execute(DeleteItineraryCostCommand request, CancellationToken ct)
    {
        var entity = await itineraryCosts.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException(
                $"Costo de itinerario con Id '{request.Id}' no encontrado."
            );

        itineraryCosts.Remove(entity);
    }
}
