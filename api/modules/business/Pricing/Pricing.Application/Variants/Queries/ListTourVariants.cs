using MediatR;
using Pricing.Application.Variants.Dtos;
using Pricing.Domain.Repositories;

namespace Pricing.Application.Variants.Queries;

/// <summary>Combinaciones ya materializadas del tour, con sus tramos.</summary>
public sealed record ListTourVariantsQuery(Guid TourId)
    : IRequest<IReadOnlyList<TourVariantResponse>>;

public sealed class ListTourVariantsQueryHandler(
    ITourVariantRepository variants,
    ITourVariantValueRepository variantValues,
    IVariantPriceTierRepository tiers,
    ISender sender
) : IRequestHandler<ListTourVariantsQuery, IReadOnlyList<TourVariantResponse>>
{
    public async Task<IReadOnlyList<TourVariantResponse>> Handle(
        ListTourVariantsQuery request,
        CancellationToken ct
    )
    {
        var items = await variants.ListByTourAsync(request.TourId, ct);
        if (items.Count == 0)
            return [];

        // Valores y tramos de todas las variantes en dos consultas, no dos por variante.
        var ids = items.Select(x => x.Id).ToList();
        var allValues = await variantValues.ListByVariantsAsync(ids, ct);
        var valuesByVariant = allValues
            .GroupBy(x => x.TourVariantId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var allTiers = await tiers.ListByVariantsAsync(ids, ct);
        var tiersByVariant = allTiers
            .GroupBy(x => x.TourVariantId)
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x.MinPax).ToList());

        var valueNames = await VariantTranslationComposer.LoadValueNamesAsync(
            sender,
            [.. allValues.Select(x => x.TourAttributeValue.VariantAttributeValueId)],
            ct
        );

        return
        [
            .. items.Select(variant =>
            {
                var combination = valuesByVariant.TryGetValue(variant.Id, out var values)
                    ? values.OrderBy(x => x.VariantAttribute.CreatedAt).ToList()
                    : [];

                return variant.ToResponse(
                    [.. combination.Select(x => x.TourAttributeValueId)],
                    BuildLabel(combination, valueNames),
                    tiersByVariant.TryGetValue(variant.Id, out var variantTiers)
                        ? [.. variantTiers.Select(x => x.ToResponse())]
                        : []
                );
            }),
        ];
    }

    /// <summary>
    /// Cae al código cuando el valor no tiene nombre traducido: es mejor mostrar "SHARED" que
    /// dejar la celda vacía.
    /// </summary>
    private static string BuildLabel(
        IReadOnlyList<Domain.Entities.TourVariantValue> combination,
        IReadOnlyDictionary<Guid, string> valueNames
    ) =>
        string.Join(
            " · ",
            combination.Select(x =>
                valueNames.NameOrNull(x.TourAttributeValue.VariantAttributeValueId)
                ?? x.TourAttributeValue.VariantAttributeValue.Code
            )
        );
}
