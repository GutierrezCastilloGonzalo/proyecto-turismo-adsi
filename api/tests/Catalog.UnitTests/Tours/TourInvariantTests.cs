using Catalog.Domain.Entities;
using Setup.Domain.Exceptions;
using Xunit;

namespace Catalog.UnitTests.Tours;

public sealed class TourInvariantTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Los_dias_deben_ser_mayores_a_cero(int days)
    {
        var ex = Assert.Throws<DomainException>(() => new Tour(days, 0));
        Assert.Equal("Los días deben ser mayores a cero.", ex.Message);
    }

    [Fact]
    public void Las_noches_no_pueden_ser_negativas()
    {
        var ex = Assert.Throws<DomainException>(() => new Tour(1, -1));
        Assert.Equal("Las noches no pueden ser negativas.", ex.Message);
    }

    [Fact]
    public void Cero_noches_es_valido_porque_existe_el_full_day()
    {
        var tour = new Tour(1, 0);

        Assert.Equal(1, tour.Days);
        Assert.Equal(0, tour.Nights);
    }

    /// <summary>
    /// Ningún interceptor sella CreatedAt. Si el constructor no lo hace queda en 0001-01-01
    /// (-infinity en Postgres) y rompe el orden por defecto del repositorio.
    /// </summary>
    [Fact]
    public void El_constructor_sella_CreatedAt()
    {
        var tour = new Tour(3, 2);

        Assert.NotEqual(default, tour.CreatedAt);
        Assert.True(tour.CreatedAt > DateTimeOffset.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public void Update_revalida_y_marca_UpdatedAt()
    {
        var tour = new Tour(3, 2);
        Assert.Null(tour.UpdatedAt);

        tour.Update(5, 4);

        Assert.Equal(5, tour.Days);
        Assert.Equal(4, tour.Nights);
        Assert.NotNull(tour.UpdatedAt);
        Assert.Throws<DomainException>(() => tour.Update(0, 1));
    }

    [Fact]
    public void Deactivate_y_Activate_mueven_IsActive_y_DeletedAt()
    {
        var tour = new Tour(3, 2);

        tour.Deactivate();
        Assert.False(tour.IsActive);
        Assert.NotNull(tour.DeletedAt);

        tour.Activate();
        Assert.True(tour.IsActive);
        Assert.Null(tour.DeletedAt);
    }
}
