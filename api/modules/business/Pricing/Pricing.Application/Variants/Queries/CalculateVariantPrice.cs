using MediatR;
using Pricing.Application.Variants.Dtos;
using Pricing.Application.Variants.Services;

namespace Pricing.Application.Variants.Queries;

/// <summary>
/// Cotiza una combinación. Es de solo lectura: no materializa la variante (ver
/// <see cref="VariantPricingService"/>).
/// </summary>
public sealed record CalculateVariantPriceQuery(
    Guid TourId,
    IReadOnlyList<Guid> TourAttributeValueIds,
    int PaxCount,
    int? GroupPaxCount = null
) : IRequest<CalculatedVariantPriceResponse>;

public sealed class CalculateVariantPriceQueryHandler(IVariantPricingService pricing)
    : IRequestHandler<CalculateVariantPriceQuery, CalculatedVariantPriceResponse>
{
    public async Task<CalculatedVariantPriceResponse> Handle(
        CalculateVariantPriceQuery request,
        CancellationToken ct
    )
    {
        var result = await pricing.CalculateAsync(
            request.TourId,
            request.TourAttributeValueIds,
            request.PaxCount,
            request.GroupPaxCount,
            ct
        );

        return new CalculatedVariantPriceResponse(
            result.TourVariantId,
            result.PricePerPax,
            request.PaxCount,
            decimal.Round(result.PricePerPax * request.PaxCount, 2),
            result.CurrencyId,
            result.CurrencyCode,
            result.FromTier,
            result.GroupProratePerPax
        );
    }
}
