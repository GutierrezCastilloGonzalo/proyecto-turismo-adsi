using FluentValidation;
using MediatR;
using Pricing.Application.Variants.Dtos;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Variants.Commands;

public sealed record CreateVariantPriceTierCommand(
    Guid TourVariantId,
    int MinPax,
    int MaxPax,
    decimal PricePerPax
) : IRequest<VariantPriceTierResponse>;

public sealed class CreateVariantPriceTierCommandValidator
    : AbstractValidator<CreateVariantPriceTierCommand>
{
    public CreateVariantPriceTierCommandValidator()
    {
        RuleFor(x => x.TourVariantId).NotEmpty();
        RuleFor(x => x.MinPax)
            .GreaterThan(0)
            .WithMessage("El mínimo de pasajeros debe ser mayor a 0.");
        RuleFor(x => x.MaxPax)
            .GreaterThanOrEqualTo(x => x.MinPax)
            .WithMessage("El máximo de pasajeros no puede ser menor al mínimo.");
        RuleFor(x => x.PricePerPax)
            .GreaterThanOrEqualTo(0)
            .WithMessage("El precio por pasajero no puede ser negativo.");
    }
}

public sealed class CreateVariantPriceTierCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateVariantPriceTierCommand> validator,
    ITourVariantRepository variants,
    IVariantPriceTierRepository tiers
) : CommandHandler<CreateVariantPriceTierCommand, VariantPriceTierResponse>(uow, validator)
{
    protected override async Task<VariantPriceTierResponse> Execute(
        CreateVariantPriceTierCommand request,
        CancellationToken ct
    )
    {
        var variant = await variants.FindByIdAsync(request.TourVariantId, ct);
        if (variant is null)
            throw new NotFoundException(
                $"Variante con Id '{request.TourVariantId}' no encontrada."
            );

        // Dos tramos que cubren el mismo pax harían que el precio dependa de cuál lea primero la
        // consulta. Se corta acá, no se resuelve con un desempate arbitrario.
        var overlaps = await tiers.ExistsOverlappingAsync(
            variant.Id,
            request.MinPax,
            request.MaxPax,
            null,
            ct
        );
        if (overlaps)
            throw new ConflictException(
                "Ya existe un tramo activo de esta variante que se solapa con ese rango de pasajeros."
            );

        var entity = new VariantPriceTier(
            variant.Id,
            request.MinPax,
            request.MaxPax,
            request.PricePerPax
        );
        tiers.Add(entity);
        return entity.ToResponse();
    }
}
