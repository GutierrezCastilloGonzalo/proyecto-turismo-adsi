using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Services.Commands;

public sealed record DeactivateServiceCommand(Guid Id) : IRequest;

public sealed class DeactivateServiceCommandValidator : AbstractValidator<DeactivateServiceCommand>
{
    public DeactivateServiceCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeactivateServiceCommandHandler(
    IUnitOfWork uow,
    IValidator<DeactivateServiceCommand> validator,
    IServiceRepository services
) : CommandHandler<DeactivateServiceCommand>(uow, validator)
{
    protected override async Task Execute(DeactivateServiceCommand request, CancellationToken ct)
    {
        var entity = await services.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Servicio con Id '{request.Id}' no encontrado.");

        // Archivar no toca las traducciones: conserva su texto para cuando se reactive.
        entity.Deactivate();
    }
}
