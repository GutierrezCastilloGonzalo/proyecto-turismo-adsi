using Catalog.Domain.Entities;
using Setup.Domain.Exceptions;
using Xunit;

namespace Catalog.UnitTests.Itineraries;

public sealed class ItineraryInvariantTests
{
    private static readonly Guid TourId = Guid.NewGuid();

    [Fact]
    public void El_tour_es_obligatorio()
    {
        var ex = Assert.Throws<DomainException>(() => new Itinerary(Guid.Empty, 1));
        Assert.Equal("El tour es obligatorio.", ex.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void El_dia_debe_ser_mayor_a_cero(int dayNumber)
    {
        var ex = Assert.Throws<DomainException>(() => new Itinerary(TourId, dayNumber));
        Assert.Equal("El número de día debe ser mayor a cero.", ex.Message);
    }

    [Fact]
    public void El_constructor_deja_la_entidad_activa()
    {
        var itinerary = new Itinerary(TourId, 3);

        Assert.Equal(TourId, itinerary.TourId);
        Assert.Equal(3, itinerary.DayNumber);
        Assert.True(itinerary.IsActive);
        Assert.Null(itinerary.DeletedAt);
    }

    /// <summary>
    /// Ningún interceptor sella CreatedAt. Si el constructor no lo hace queda en 0001-01-01
    /// (-infinity en Postgres) y rompe el orden del listado.
    /// </summary>
    [Fact]
    public void El_constructor_sella_CreatedAt()
    {
        var itinerary = new Itinerary(TourId, 1);

        Assert.NotEqual(default, itinerary.CreatedAt);
        Assert.True(itinerary.CreatedAt > DateTimeOffset.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public void Update_cambia_el_dia_y_marca_UpdatedAt()
    {
        var itinerary = new Itinerary(TourId, 1);
        Assert.Null(itinerary.UpdatedAt);

        itinerary.Update(4);

        Assert.Equal(4, itinerary.DayNumber);
        Assert.NotNull(itinerary.UpdatedAt);
    }

    [Fact]
    public void Update_con_dia_invalido_lanza_y_no_muta()
    {
        var itinerary = new Itinerary(TourId, 2);

        Assert.Throws<DomainException>(() => itinerary.Update(0));
        Assert.Equal(2, itinerary.DayNumber);
    }
}
