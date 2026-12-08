using Catalog.Domain;
using Catalog.Domain.Entities;
using Setup.Domain.Exceptions;
using Xunit;

namespace Catalog.UnitTests.TourLinks;

public sealed class BillingRulesTests
{
    [Fact]
    public void Meal_acepta_persona_y_lote_pero_no_habitacion()
    {
        Assert.True(BillingRules.IsUnitAllowed(Service.ServiceTypes.Meal, "PER_PERSON"));
        Assert.True(BillingRules.IsUnitAllowed(Service.ServiceTypes.Meal, "PER_LOT"));
        Assert.False(BillingRules.IsUnitAllowed(Service.ServiceTypes.Meal, "PER_ROOM_NIGHT"));
    }

    [Fact]
    public void Lodging_acepta_hotel_y_airbnb()
    {
        Assert.True(BillingRules.IsUnitAllowed(Service.ServiceTypes.Lodging, "PER_ROOM_NIGHT"));
        Assert.True(BillingRules.IsUnitAllowed(Service.ServiceTypes.Lodging, "PER_NIGHT_FLAT"));
        Assert.False(BillingRules.IsUnitAllowed(Service.ServiceTypes.Lodging, "PER_VEHICLE_TRIP"));
    }

    [Fact]
    public void Free_siempre_vale_y_other_acepta_todo()
    {
        Assert.True(BillingRules.IsUnitAllowed(Service.ServiceTypes.Ticket, "FREE"));
        Assert.True(BillingRules.IsUnitAllowed(Service.ServiceTypes.Other, "PER_VEHICLE_TRIP"));
    }

    [Fact]
    public void Service_nace_other_y_se_tipa()
    {
        var service = Service.Create();

        Assert.Equal("OTHER", service.ServiceType);

        service.SetServiceType(Service.ServiceTypes.Lodging);

        Assert.Equal("LODGING", service.ServiceType);
    }

    [Fact]
    public void Service_tipo_desconocido_se_rechaza() =>
        Assert.Throws<DomainException>(() => Service.Create().SetServiceType("SPACESHIP"));
}
