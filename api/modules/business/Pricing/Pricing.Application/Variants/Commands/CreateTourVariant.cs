using FluentValidation;
using MediatR;
using Pricing.Application.Variants.Dtos;
using Pricing.Application.Variants.Services;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;

namespace Pricing.Application.Variants.Commands;

/// <summary>
/// Materializa una combinación a mano. Normalmente las variantes nacen solas al vender, pero hay
/// dos casos en que el admin necesita crearla antes: configurarle tramos por volumen (los tramos
/// cuelgan de la variante, así que sin ella no hay dónde ponerlos) y el modo
/// <see cref="Domain.Enums.VariantCreationMode.Always"/>.
/// </summary>
public sealed record CreateTourVariantCommand(
    Guid TourId,
    IReadOnlyList<Guid> TourAttributeValueIds
) : IRequest<TourVariantResponse>;

public sealed class CreateTourVariantCommandValidator : AbstractValidator<CreateTourVariantCommand>
{
    public CreateTourVariantCommandValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.TourAttributeValueIds).NotNull();
    }
}

public sealed class CreateTourVariantCommandHandler(
    IUnitOfWork uow,
    IValidator<CreateTourVariantCommand> validator,
    ITourVariantProvisioner provisioner,
    IVariantPriceTierRepository tiers
) : CommandHandler<CreateTourVariantCommand, TourVariantResponse>(uow, validator)
{
    protected override async Task<TourVariantResponse> Execute(
        CreateTourVariantCommand request,
        CancellationToken ct
    )
    {
        var provisioned = await provisioner.GetOrCreateAsync(
            request.TourId,
            request.TourAttributeValueIds,
            ct
        );

        var variantTiers = await tiers.ListByVariantAsync(provisioned.Variant.Id, ct);
        return provisioned.Variant.ToResponse(
            [.. provisioned.Values.Select(x => x.Value.Id)],
            provisioned.BuildLabel(),
            [.. variantTiers.Select(x => x.ToResponse())]
        );
    }
}
