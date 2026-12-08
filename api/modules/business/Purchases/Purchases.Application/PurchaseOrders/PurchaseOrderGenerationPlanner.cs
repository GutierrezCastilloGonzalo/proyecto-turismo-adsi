using Sales.Domain.Entities;

namespace Purchases.Application.PurchaseOrders;

/// <summary>Un costo del itinerario visto por la generación: sólo lo que decide si y dónde se compra.</summary>
public sealed record GenerationCandidate(
    Guid CostId,
    Guid? SupplierId,
    Guid? CurrencyId,
    string BillingUnit,
    decimal? UnitPrice
);

/// <summary>Una orden DRAFT de la reserva que puede recibir más líneas.</summary>
public sealed record ExistingDraft(Guid OrderId, Guid SupplierId, Guid CurrencyId);

/// <summary>
/// Una orden a crear (<see cref="ExistingOrderId"/> null) o un borrador al que sumar líneas, con
/// los costos que le tocan en el orden en que llegaron.
/// </summary>
public sealed record PlannedOrder(
    Guid SupplierId,
    Guid CurrencyId,
    Guid? ExistingOrderId,
    IReadOnlyList<Guid> CostIds
);

public sealed record SkippedCost(Guid CostId, string Reason);

public sealed record GenerationPlan(
    IReadOnlyList<PlannedOrder> Orders,
    IReadOnlyList<SkippedCost> Skipped
);

/// <summary>
/// Decide qué costos de la venta se compran y en qué orden caen, sin tocar la base: agrupa por
/// (proveedor, moneda) porque una orden es de UN proveedor en UNA moneda, y reusa el borrador de
/// ese par si la reserva ya tiene uno. Separado del handler para probar las reglas sin Postgres.
/// </summary>
public static class PurchaseOrderGenerationPlanner
{
    public const string ReasonAlreadyOrdered = "ALREADY_ORDERED";
    public const string ReasonFree = "FREE";
    public const string ReasonNoSupplier = "NO_SUPPLIER";

    /// <param name="candidates">Costos a considerar, en el orden en que deben quedar las líneas.</param>
    /// <param name="alreadyOrderedCostIds">Costos que ya tienen línea en una orden viva.</param>
    /// <param name="drafts">Borradores de la reserva, del más viejo al más nuevo.</param>
    public static GenerationPlan Plan(
        IReadOnlyList<GenerationCandidate> candidates,
        IReadOnlySet<Guid> alreadyOrderedCostIds,
        IReadOnlyList<ExistingDraft> drafts
    )
    {
        var skipped = new List<SkippedCost>();
        var keys = new List<(Guid SupplierId, Guid CurrencyId)>();
        var costsByKey = new Dictionary<(Guid SupplierId, Guid CurrencyId), List<Guid>>();

        foreach (var candidate in candidates)
        {
            var reason = SkipReason(candidate, alreadyOrderedCostIds);
            if (reason is not null)
            {
                skipped.Add(new SkippedCost(candidate.CostId, reason));
                continue;
            }

            var key = (candidate.SupplierId!.Value, candidate.CurrencyId!.Value);
            if (!costsByKey.TryGetValue(key, out var costIds))
            {
                costIds = [];
                costsByKey[key] = costIds;
                keys.Add(key);
            }
            costIds.Add(candidate.CostId);
        }

        var orders = keys.Select(key => new PlannedOrder(
                key.SupplierId,
                key.CurrencyId,
                drafts
                    .FirstOrDefault(d =>
                        d.SupplierId == key.SupplierId && d.CurrencyId == key.CurrencyId
                    )
                    ?.OrderId,
                costsByKey[key]
            ))
            .ToList();

        return new GenerationPlan(orders, skipped);
    }

    /// <summary>
    /// "Ya pedido" primero: aunque el costo haya cambiado después (otro proveedor, FREE), lo que
    /// importa es que ya está en una orden. Un costo no-FREE siempre trae precio y moneda (lo
    /// garantiza <see cref="BookingItineraryCost"/>); si faltaran, no hay nada que pedir y cuenta
    /// como FREE.
    /// </summary>
    private static string? SkipReason(
        GenerationCandidate candidate,
        IReadOnlySet<Guid> alreadyOrderedCostIds
    )
    {
        if (alreadyOrderedCostIds.Contains(candidate.CostId))
            return ReasonAlreadyOrdered;
        if (
            candidate.BillingUnit == BookingItineraryCost.BillingUnits.Free
            || candidate.UnitPrice is null
            || candidate.CurrencyId is null
        )
            return ReasonFree;
        if (candidate.SupplierId is null)
            return ReasonNoSupplier;
        return null;
    }
}
