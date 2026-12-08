using FluentValidation;
using MediatR;
using Pricing.Application.Variants.Dtos;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Variants.Commands;

public sealed record UpdateVariantPriceTierCommand(
    Guid TierId,
    int MinPax,
    int MaxPax,
    decimal PricePerPax
) : IRequest<VariantPriceTierResponse>;

public sealed class UpdateVariantPriceTierCommandValidator
    : AbstractValidator<UpdateVariantPriceTierCommand>
{
    public UpdateVariantPriceTierCommandValidator()
    {
        RuleFor(x => x.TierId).NotEmpty();
        RuleFor(x => x.MinPax).GreaterThan(0);
        RuleFor(x => x.MaxPax).GreaterThanOrEqualTo(x => x.MinPax);
        RuleFor(x => x.PricePerPax).GreaterThanOrEqualTo(0);
    }
}

public sealed class UpdateVariantPriceTierCommandHandler(
    IUnitOfWork uow,
    IValidator<UpdateVariantPriceTierCommand> validator,
    IVariantPriceTierRepository tiers
) : CommandHandler<UpdateVariantPriceTierCommand, VariantPriceTierResponse>(uow, validator)
{
    protected override async Task<VariantPriceTierResponse> Execute(
        UpdateVariantPriceTierCommand request,
        CancellationToken ct
    )
    {
        var entity = await tiers.FindByIdAsync(request.TierId, ct);
        if (entity is null)
            throw new NotFoundException($"Tramo con Id '{request.TierId}' no encontrado.");

        var overlaps = await tiers.ExistsOverlappingAsync(
            entity.TourVariantId,
            request.MinPax,
            request.MaxPax,
            entity.Id,
            ct
        );
        if (overlaps)
            throw new ConflictException(
                "Ya existe otro tramo activo de esta variante que se solapa con ese rango de pasajeros."
            );

        entity.Update(request.MinPax, request.MaxPax, request.PricePerPax);
        return entity.ToResponse();
    }
}
