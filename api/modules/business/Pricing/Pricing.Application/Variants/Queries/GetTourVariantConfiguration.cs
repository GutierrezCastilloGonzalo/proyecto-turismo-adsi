using MediatR;
using Pricing.Application.Variants.Dtos;
using Pricing.Domain.Repositories;

namespace Pricing.Application.Variants.Queries;

/// <summary>
/// Los ejes del tour con sus valores habilitados y extras. Es lo que alimenta la matriz del admin
/// y el selector de combinación al cotizar.
/// </summary>
public sealed record GetTourVariantConfigurationQuery(Guid TourId)
    : IRequest<IReadOnlyList<TourAttributeLineResponse>>;

public sealed class GetTourVariantConfigurationQueryHandler(
    ITourAttributeLineRepository lines,
    ITourAttributeValueRepository values,
    ISender sender
) : IRequestHandler<GetTourVariantConfigurationQuery, IReadOnlyList<TourAttributeLineResponse>>
{
    public async Task<IReadOnlyList<TourAttributeLineResponse>> Handle(
        GetTourVariantConfigurationQuery request,
        CancellationToken ct
    )
    {
        var tourLines = await lines.ListByTourAsync(request.TourId, ct);
        if (tourLines.Count == 0)
            return [];

        // Una sola consulta para todos los valores del tour en vez de una por línea.
        var allValues = await values.ListByTourAsync(request.TourId, ct);
        var valuesByLine = allValues
            .GroupBy(x => x.TourAttributeLineId)
            .ToDictionary(g => g.Key, g => g.ToList());

        // Los nombres visibles viven en i18n: dos consultas más para todo el lote, no una por fila.
        var attributeNames = await VariantTranslationComposer.LoadAttributeNamesAsync(
            sender,
            [.. tourLines.Select(x => x.VariantAttributeId)],
            ct
        );
        var valueNames = await VariantTranslationComposer.LoadValueNamesAsync(
            sender,
            [.. allValues.Select(x => x.VariantAttributeValueId)],
            ct
        );

        return
        [
            .. tourLines.Select(line =>
                line.ToResponse(
                    line.VariantAttribute.Code,
                    attributeNames.NameOrNull(line.VariantAttributeId),
                    valuesByLine.TryGetValue(line.Id, out var lineValues)
                        ?
                        [
                            .. lineValues.Select(x =>
                                x.ToResponse(valueNames.NameOrNull(x.VariantAttributeValueId))
                            ),
                        ]
                        : []
                )
            ),
        ];
    }
}
