using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Tours.Commands;

public sealed record ActivateTourCommand(Guid Id) : IRequest;

public sealed class ActivateTourCommandValidator : AbstractValidator<ActivateTourCommand>
{
    public ActivateTourCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class ActivateTourCommandHandler(
    IUnitOfWork uow,
    IValidator<ActivateTourCommand> validator,
    ITourRepository tours
) : CommandHandler<ActivateTourCommand>(uow, validator)
{
    protected override async Task Execute(ActivateTourCommand request, CancellationToken ct)
    {
        var entity = await tours.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Tour con Id '{request.Id}' no encontrado.");

        entity.Activate();
    }
}
