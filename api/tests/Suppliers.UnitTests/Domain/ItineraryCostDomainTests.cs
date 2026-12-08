using Setup.Domain.Exceptions;
using Suppliers.Domain.Entities;

namespace Suppliers.UnitTests.Domain;

public sealed class ItineraryCostDomainTests
{
    private readonly Guid _itineraryId = Guid.NewGuid();
    private readonly Guid _serviceId = Guid.NewGuid();
    private readonly Guid _currencyId = Guid.NewGuid();

    [Fact]
    public void PerNightFlat_totals_nights()
    {
        var cost = new ItineraryCost(
            _itineraryId,
            _serviceId,
            null,
            ItineraryCost.BillingUnits.PerNightFlat,
            3m,
            200m,
            _currencyId
        );

        Assert.Equal(600m, cost.LineTotal);
        Assert.Equal(150m, cost.PerPaxShare(4));
    }

    [Fact]
    public void PerVehicleTrip_prorates_over_pax()
    {
        var cost = new ItineraryCost(
            _itineraryId,
            _serviceId,
            null,
            ItineraryCost.BillingUnits.PerVehicleTrip,
            1m,
            400m,
            _currencyId
        );

        Assert.Equal(400m, cost.LineTotal);
        Assert.Equal(100m, cost.PerPaxShare(4));
    }

    [Fact]
    public void Free_totals_zero()
    {
        var cost = new ItineraryCost(
            _itineraryId,
            _serviceId,
            null,
            ItineraryCost.BillingUnits.Free,
            1m,
            null,
            null
        );

        Assert.Equal(0m, cost.LineTotal);
    }

    [Fact]
    public void Unknown_billing_unit_is_rejected() =>
        Assert.Throws<DomainException>(() =>
            new ItineraryCost(_itineraryId, _serviceId, null, "HOURLY", 1m, 10m, _currencyId)
        );

    [Fact]
    public void Zero_quantity_is_rejected() =>
        Assert.Throws<DomainException>(() =>
            new ItineraryCost(
                _itineraryId,
                _serviceId,
                null,
                ItineraryCost.BillingUnits.PerLot,
                0m,
                300m,
                _currencyId
            )
        );
}
