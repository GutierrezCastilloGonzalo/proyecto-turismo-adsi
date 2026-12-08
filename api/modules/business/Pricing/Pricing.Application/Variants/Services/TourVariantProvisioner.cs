using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;

namespace Pricing.Application.Variants.Services;

/// <summary>
/// La variante más los valores con que se resolvió. El caller necesita ambos: la venta guarda el
/// id de la variante y además congela su etiqueta legible.
/// </summary>
public sealed record ProvisionedVariant(
    TourVariant Variant,
    IReadOnlyList<ResolvedCombinationValue> Values
)
{
    /// <summary>
    /// Etiqueta legible de la combinación ("PRIVATE · ADULT · FOREIGN"), en el orden de los ejes
    /// del tour. Se congela en la línea de reserva porque los valores se pueden renombrar o
    /// archivar después, y una reserva vieja tiene que seguir diciendo qué se vendió.
    /// Requiere la navegación <c>VariantAttributeValue</c> cargada.
    /// </summary>
    /// <param name="nameOf">
    /// Nombre visible del valor en el idioma de la venta. Los valores de eje sólo guardan un
    /// código estable en <c>pricing</c> —el nombre vive en i18n—, así que sin esto la etiqueta
    /// queda en códigos ("PRIVATE · ADULT") y eso es lo que termina viendo el asesor. Se cae al
    /// código cuando el valor no está traducido: mejor un código que un hueco.
    /// </param>
    public string BuildLabel(Func<Guid, string?>? nameOf = null) =>
        string.Join(
            " · ",
            Values
                .OrderBy(x => x.Line.SortOrder)
                .Select(x =>
                {
                    var name = nameOf?.Invoke(x.Value.VariantAttributeValueId);
                    return string.IsNullOrWhiteSpace(name)
                        ? x.Value.VariantAttributeValue.Code
                        : name;
                })
        );
}

public interface ITourVariantProvisioner
{
    /// <summary>
    /// Devuelve la variante de esa combinación, creándola si es la primera vez que se vende.
    /// No hace SaveChanges: lo cierra el <c>CommandHandler</c> que la invoca.
    /// </summary>
    Task<ProvisionedVariant> GetOrCreateAsync(
        Guid tourId,
        IReadOnlyCollection<Guid> tourAttributeValueIds,
        CancellationToken ct = default
    );
}

/// <summary>
/// Materializa combinaciones bajo demanda (el modo dinámico de Odoo). Se invoca al vender, no al
/// cotizar, para que la tabla guarde lo que el negocio realmente vendió.
/// </summary>
public sealed class TourVariantProvisioner(
    ITourVariantCombinationResolver combinations,
    ITourVariantRepository variants,
    ITourVariantValueRepository variantValues
) : ITourVariantProvisioner
{
    public async Task<ProvisionedVariant> GetOrCreateAsync(
        Guid tourId,
        IReadOnlyCollection<Guid> tourAttributeValueIds,
        CancellationToken ct = default
    )
    {
        var chosen = await combinations.ResolveAsync(tourId, tourAttributeValueIds, ct);
        var signature = TourVariant.BuildSignature([.. chosen.Select(x => x.Value.Id)]);

        var existing = await variants.FindBySignatureAsync(tourId, signature, ct);
        if (existing is not null)
            return new ProvisionedVariant(existing, chosen);

        // Buscar-y-crear es intrínsecamente competitivo: dos ventas simultáneas de una combinación
        // nueva pueden pasar las dos por acá. Quien garantiza que no queden duplicadas es el índice
        // único (TourId, CombinationSignature); el perdedor falla al guardar y reintenta.
        var variant = new TourVariant(tourId, [.. chosen.Select(x => x.Value.Id)]);
        variants.Add(variant);

        foreach (var (value, line) in chosen)
            variantValues.Add(new TourVariantValue(variant.Id, value.Id, line.VariantAttributeId));

        return new ProvisionedVariant(variant, chosen);
    }
}
