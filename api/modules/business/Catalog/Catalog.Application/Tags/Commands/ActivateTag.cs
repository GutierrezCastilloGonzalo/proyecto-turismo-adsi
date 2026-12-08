using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Tags.Commands;

public sealed record ActivateTagCommand(Guid Id) : IRequest;

public sealed class ActivateTagCommandValidator : AbstractValidator<ActivateTagCommand>
{
    public ActivateTagCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class ActivateTagCommandHandler(
    IUnitOfWork uow,
    IValidator<ActivateTagCommand> validator,
    ITagRepository tags
) : CommandHandler<ActivateTagCommand>(uow, validator)
{
    protected override async Task Execute(ActivateTagCommand request, CancellationToken ct)
    {
        var entity = await tags.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Tag con Id '{request.Id}' no encontrado.");

        entity.Activate();
    }
}
