using FluentValidation;
using MediatR;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.ReversalReasons.Commands;

public sealed record ToggleReversalReasonCommand(Guid Id, bool IsActive) : IRequest;

public sealed class ToggleReversalReasonValidator : AbstractValidator<ToggleReversalReasonCommand>
{
    public ToggleReversalReasonValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class ToggleReversalReasonHandler(
    IUnitOfWork uow,
    IValidator<ToggleReversalReasonCommand> validator,
    IReversalReasonRepository reasons
) : CommandHandler<ToggleReversalReasonCommand>(uow, validator)
{
    protected override async Task Execute(ToggleReversalReasonCommand request, CancellationToken ct)
    {
        var entity = await reasons.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Motivo con Id '{request.Id}' no encontrado.");

        if (request.IsActive)
            entity.Restore();
        else
            entity.SoftDelete();
    }
}
