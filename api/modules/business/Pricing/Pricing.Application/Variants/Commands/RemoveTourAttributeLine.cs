using FluentValidation;
using MediatR;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Variants.Commands;

/// <summary>
/// Archiva el eje del tour (soft-delete), no lo borra. Las variantes ya vendidas siguen apuntando
/// a los valores de esta línea, así que el histórico se conserva; lo que deja de poderse es vender
/// combinaciones nuevas con ese eje, porque el resolver rechaza las líneas archivadas.
/// </summary>
public sealed record RemoveTourAttributeLineCommand(Guid LineId) : IRequest;

public sealed class RemoveTourAttributeLineCommandValidator
    : AbstractValidator<RemoveTourAttributeLineCommand>
{
    public RemoveTourAttributeLineCommandValidator()
    {
        RuleFor(x => x.LineId).NotEmpty();
    }
}

public sealed class RemoveTourAttributeLineCommandHandler(
    IUnitOfWork uow,
    IValidator<RemoveTourAttributeLineCommand> validator,
    ITourAttributeLineRepository lines
) : CommandHandler<RemoveTourAttributeLineCommand>(uow, validator)
{
    protected override async Task Execute(
        RemoveTourAttributeLineCommand request,
        CancellationToken ct
    )
    {
        var entity = await lines.FindByIdAsync(request.LineId, ct);
        if (entity is null)
            throw new NotFoundException($"Línea con Id '{request.LineId}' no encontrada.");

        entity.Deactivate();
    }
}
