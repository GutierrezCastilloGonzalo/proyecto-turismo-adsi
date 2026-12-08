using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Tags.Commands;

public sealed record DeactivateTagCommand(Guid Id) : IRequest;

public sealed class DeactivateTagCommandValidator : AbstractValidator<DeactivateTagCommand>
{
    public DeactivateTagCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeactivateTagCommandHandler(
    IUnitOfWork uow,
    IValidator<DeactivateTagCommand> validator,
    ITagRepository tags
) : CommandHandler<DeactivateTagCommand>(uow, validator)
{
    protected override async Task Execute(DeactivateTagCommand request, CancellationToken ct)
    {
        var entity = await tags.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Tag con Id '{request.Id}' no encontrado.");

        // Archivar no toca las traducciones: conserva su texto para cuando se reactive.
        entity.Deactivate();
    }
}
