using Pricing.Domain.Entities;
using Pricing.Domain.Enums;
using Pricing.Domain.Repositories;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Variants.Services;

/// <summary>Un valor elegido junto a la línea del tour de la que proviene.</summary>
public sealed record ResolvedCombinationValue(TourAttributeValue Value, TourAttributeLine Line);

public interface ITourVariantCombinationResolver
{
    /// <summary>
    /// Valida que la combinación pedida sea del tour y devuelve cada valor con su línea
    /// resuelta. Acepta cualquier subconjunto de ejes (vacío = precio base): lo no elegido
    /// cotiza a base y la variante se identifica con lo elegido.
    /// </summary>
    Task<IReadOnlyList<ResolvedCombinationValue>> ResolveAsync(
        Guid tourId,
        IReadOnlyCollection<Guid> tourAttributeValueIds,
        CancellationToken ct = default
    );

    /// <summary>
    /// Valida los valores de ejes <see cref="VariantCreationMode.Never"/>: los que se eligen al
    /// reservar y viajan como dato de la línea. A diferencia de la combinación, son opcionales —
    /// no hace falta elegir uno por cada eje.
    /// </summary>
    Task<IReadOnlyList<ResolvedCombinationValue>> ResolveOptionalAsync(
        Guid tourId,
        IReadOnlyCollection<Guid> tourAttributeValueIds,
        CancellationToken ct = default
    );
}

/// <summary>
/// Regla única de qué cuenta como combinación válida de un tour. Vive aparte porque la usan tanto
/// la cotización (solo lectura) como el alta de la variante (escritura), y si cada una llevara su
/// propia copia terminarían aceptando cosas distintas.
/// </summary>
public sealed class TourVariantCombinationResolver(
    ITourAttributeLineRepository lines,
    ITourAttributeValueRepository values
) : ITourVariantCombinationResolver
{
    public async Task<IReadOnlyList<ResolvedCombinationValue>> ResolveAsync(
        Guid tourId,
        IReadOnlyCollection<Guid> tourAttributeValueIds,
        CancellationToken ct = default
    )
    {
        var tourLines = await lines.ListByTourAsync(tourId, ct);
        var lineById = tourLines.ToDictionary(x => x.Id);

        // Un eje Never no participa de la combinación: se elige al reservar y viaja como dato de
        // la línea, sin cambiar precio ni identidad de la variante.
        var chosenValues = await values.ListByIdsAsync(tourAttributeValueIds, ct);

        var missing = tourAttributeValueIds.Except(chosenValues.Select(x => x.Id)).ToList();
        DomainException.ThrowIf(
            missing.Count > 0,
            $"Hay valores que no existen o están archivados: {string.Join(", ", missing)}."
        );

        var resolved = new List<ResolvedCombinationValue>(chosenValues.Count);
        foreach (var value in chosenValues)
        {
            // Si la línea no está entre las del tour, el valor es de otro tour: no existe forma
            // legítima de que llegue acá, así que se corta en vez de cotizarlo igual.
            DomainException.ThrowIf(
                !lineById.TryGetValue(value.TourAttributeLineId, out var line),
                "La combinación incluye un valor que no pertenece a este tour."
            );
            DomainException.ThrowIf(!line!.IsActive, "La combinación incluye un eje archivado.");
            DomainException.ThrowIf(
                line.CreationMode == VariantCreationMode.Never,
                "La combinación incluye un eje que este tour no usa para generar variantes."
            );

            resolved.Add(new ResolvedCombinationValue(value, line));
        }

        var chosenLineIds = resolved.Select(x => x.Line.Id).ToList();
        DomainException.ThrowIf(
            chosenLineIds.Distinct().Count() != chosenLineIds.Count,
            "La combinación elige más de un valor para el mismo eje."
        );

        return resolved;
    }

    public async Task<IReadOnlyList<ResolvedCombinationValue>> ResolveOptionalAsync(
        Guid tourId,
        IReadOnlyCollection<Guid> tourAttributeValueIds,
        CancellationToken ct = default
    )
    {
        if (tourAttributeValueIds.Count == 0)
            return [];

        var lineById = (await lines.ListByTourAsync(tourId, ct)).ToDictionary(x => x.Id);
        var chosenValues = await values.ListByIdsAsync(tourAttributeValueIds, ct);

        var missing = tourAttributeValueIds.Except(chosenValues.Select(x => x.Id)).ToList();
        DomainException.ThrowIf(
            missing.Count > 0,
            $"Hay opciones que no existen o están archivadas: {string.Join(", ", missing)}."
        );

        var resolved = new List<ResolvedCombinationValue>(chosenValues.Count);
        foreach (var value in chosenValues)
        {
            DomainException.ThrowIf(
                !lineById.TryGetValue(value.TourAttributeLineId, out var line),
                "Se eligió una opción que no pertenece a este tour."
            );
            DomainException.ThrowIf(!line!.IsActive, "Se eligió una opción de un eje archivado.");
            // Al revés que la combinación: acá solo entran los ejes que NO generan variante.
            DomainException.ThrowIf(
                line.CreationMode != VariantCreationMode.Never,
                "Ese eje forma parte de la combinación, no es una opción de la línea."
            );

            resolved.Add(new ResolvedCombinationValue(value, line));
        }

        var chosenLineIds = resolved.Select(x => x.Line.Id).ToList();
        DomainException.ThrowIf(
            chosenLineIds.Distinct().Count() != chosenLineIds.Count,
            "Se eligió más de una opción para el mismo eje."
        );

        return resolved;
    }
}
