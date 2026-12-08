using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Services.Commands;

public sealed record ActivateServiceCommand(Guid Id) : IRequest;

public sealed class ActivateServiceCommandValidator : AbstractValidator<ActivateServiceCommand>
{
    public ActivateServiceCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class ActivateServiceCommandHandler(
    IUnitOfWork uow,
    IValidator<ActivateServiceCommand> validator,
    IServiceRepository services
) : CommandHandler<ActivateServiceCommand>(uow, validator)
{
    protected override async Task Execute(ActivateServiceCommand request, CancellationToken ct)
    {
        var entity = await services.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Servicio con Id '{request.Id}' no encontrado.");

        entity.Activate();
    }
}
