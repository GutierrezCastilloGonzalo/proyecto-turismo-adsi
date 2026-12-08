using FluentValidation;
using MediatR;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Variants.Commands;

/// <summary>
/// Archiva el tramo. La variante vuelve a cotizar por base + extras, que es el comportamiento por
/// defecto de una combinación sin tramos configurados.
/// </summary>
public sealed record RemoveVariantPriceTierCommand(Guid TierId) : IRequest;

public sealed class RemoveVariantPriceTierCommandValidator
    : AbstractValidator<RemoveVariantPriceTierCommand>
{
    public RemoveVariantPriceTierCommandValidator()
    {
        RuleFor(x => x.TierId).NotEmpty();
    }
}

public sealed class RemoveVariantPriceTierCommandHandler(
    IUnitOfWork uow,
    IValidator<RemoveVariantPriceTierCommand> validator,
    IVariantPriceTierRepository tiers
) : CommandHandler<RemoveVariantPriceTierCommand>(uow, validator)
{
    protected override async Task Execute(
        RemoveVariantPriceTierCommand request,
        CancellationToken ct
    )
    {
        var entity = await tiers.FindByIdAsync(request.TierId, ct);
        if (entity is null)
            throw new NotFoundException($"Tramo con Id '{request.TierId}' no encontrado.");

        entity.Deactivate();
    }
}
