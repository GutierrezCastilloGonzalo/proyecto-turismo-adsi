using Purchases.Application.PurchaseOrders;

namespace Purchases.UnitTests.Application;

public sealed class PurchaseOrderGenerationPlannerTests
{
    private static readonly Guid SupplierA = Guid.NewGuid();
    private static readonly Guid SupplierB = Guid.NewGuid();
    private static readonly Guid Usd = Guid.NewGuid();
    private static readonly Guid Pen = Guid.NewGuid();

    private static readonly IReadOnlySet<Guid> NothingOrdered = new HashSet<Guid>();

    private static GenerationCandidate Cost(
        Guid? supplierId,
        Guid? currencyId,
        string billingUnit = "PER_PERSON",
        decimal? unitPrice = 10m
    ) => new(Guid.NewGuid(), supplierId, currencyId, billingUnit, unitPrice);

    [Fact]
    public void Plan_GroupsBySupplierAndCurrency_InFirstAppearanceOrder()
    {
        var aUsd1 = Cost(SupplierA, Usd);
        var bUsd = Cost(SupplierB, Usd);
        var aPen = Cost(SupplierA, Pen);
        var aUsd2 = Cost(SupplierA, Usd);

        var plan = PurchaseOrderGenerationPlanner.Plan(
            [aUsd1, bUsd, aPen, aUsd2],
            NothingOrdered,
            []
        );

        Assert.Empty(plan.Skipped);
        Assert.Equal(3, plan.Orders.Count);

        Assert.Equal(SupplierA, plan.Orders[0].SupplierId);
        Assert.Equal(Usd, plan.Orders[0].CurrencyId);
        Assert.Equal([aUsd1.CostId, aUsd2.CostId], plan.Orders[0].CostIds);

        Assert.Equal(SupplierB, plan.Orders[1].SupplierId);
        Assert.Equal([bUsd.CostId], plan.Orders[1].CostIds);

        Assert.Equal(SupplierA, plan.Orders[2].SupplierId);
        Assert.Equal(Pen, plan.Orders[2].CurrencyId);
        Assert.Equal([aPen.CostId], plan.Orders[2].CostIds);

        Assert.All(plan.Orders, o => Assert.Null(o.ExistingOrderId));
    }

    [Fact]
    public void Plan_ReusesTheDraftOfTheSamePair_AndOnlyThatOne()
    {
        var aUsd = Cost(SupplierA, Usd);
        var aPen = Cost(SupplierA, Pen);
        var draftAUsd = new ExistingDraft(Guid.NewGuid(), SupplierA, Usd);
        var draftBUsd = new ExistingDraft(Guid.NewGuid(), SupplierB, Usd);

        var plan = PurchaseOrderGenerationPlanner.Plan(
            [aUsd, aPen],
            NothingOrdered,
            [draftBUsd, draftAUsd]
        );

        Assert.Equal(draftAUsd.OrderId, plan.Orders[0].ExistingOrderId);
        Assert.Null(plan.Orders[1].ExistingOrderId);
    }

    [Fact]
    public void Plan_WithTwoDraftsOfTheSamePair_UsesTheFirst()
    {
        var aUsd = Cost(SupplierA, Usd);
        var older = new ExistingDraft(Guid.NewGuid(), SupplierA, Usd);
        var newer = new ExistingDraft(Guid.NewGuid(), SupplierA, Usd);

        var plan = PurchaseOrderGenerationPlanner.Plan([aUsd], NothingOrdered, [older, newer]);

        Assert.Equal(older.OrderId, Assert.Single(plan.Orders).ExistingOrderId);
    }

    [Fact]
    public void Plan_SkipsWithTheRightReason()
    {
        var noSupplier = Cost(null, Usd);
        var free = Cost(SupplierA, null, "FREE", null);
        var ordered = Cost(SupplierA, Usd);
        var eligible = Cost(SupplierA, Usd);

        var plan = PurchaseOrderGenerationPlanner.Plan(
            [noSupplier, free, ordered, eligible],
            new HashSet<Guid> { ordered.CostId },
            []
        );

        Assert.Equal([eligible.CostId], Assert.Single(plan.Orders).CostIds);
        Assert.Equal(
            [
                new SkippedCost(noSupplier.CostId, PurchaseOrderGenerationPlanner.ReasonNoSupplier),
                new SkippedCost(free.CostId, PurchaseOrderGenerationPlanner.ReasonFree),
                new SkippedCost(
                    ordered.CostId,
                    PurchaseOrderGenerationPlanner.ReasonAlreadyOrdered
                ),
            ],
            plan.Skipped
        );
    }

    [Fact]
    public void Plan_AlreadyOrdered_WinsOverFreeAndNoSupplier()
    {
        // El costo se editó después de pedirlo: ahora es FREE y sin proveedor, pero sigue en una
        // orden viva y eso es lo que el asesor necesita ver.
        var edited = Cost(null, null, "FREE", null);

        var plan = PurchaseOrderGenerationPlanner.Plan(
            [edited],
            new HashSet<Guid> { edited.CostId },
            []
        );

        Assert.Equal(
            PurchaseOrderGenerationPlanner.ReasonAlreadyOrdered,
            Assert.Single(plan.Skipped).Reason
        );
    }

    [Fact]
    public void Plan_FreeWithoutSupplier_IsFree_NotNoSupplier()
    {
        // Sin proveedor y gratis a la vez: la regla de prioridad decide FREE.
        var free = Cost(null, null, "FREE", null);

        var plan = PurchaseOrderGenerationPlanner.Plan([free], NothingOrdered, []);

        Assert.Empty(plan.Orders);
        Assert.Equal(PurchaseOrderGenerationPlanner.ReasonFree, Assert.Single(plan.Skipped).Reason);
    }

    [Fact]
    public void Plan_WithNoCandidates_IsEmpty()
    {
        var plan = PurchaseOrderGenerationPlanner.Plan([], NothingOrdered, []);

        Assert.Empty(plan.Orders);
        Assert.Empty(plan.Skipped);
    }
}
