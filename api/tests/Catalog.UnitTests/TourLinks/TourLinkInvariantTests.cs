using Catalog.Domain.Entities;
using Setup.Domain.Exceptions;
using Xunit;

namespace Catalog.UnitTests.TourLinks;

public sealed class TourLinkInvariantTests
{
    private static readonly Guid TourId = Guid.NewGuid();
    private static readonly Guid ServiceId = Guid.NewGuid();
    private static readonly Guid RecommendationId = Guid.NewGuid();

    [Fact]
    public void TourService_exige_el_tour()
    {
        var ex = Assert.Throws<DomainException>(() => new TourService(Guid.Empty, ServiceId, true));
        Assert.Equal("El tour es obligatorio.", ex.Message);
    }

    [Fact]
    public void TourService_exige_el_servicio()
    {
        var ex = Assert.Throws<DomainException>(() => new TourService(TourId, Guid.Empty, true));
        Assert.Equal("El servicio es obligatorio.", ex.Message);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TourService_conserva_el_flag(bool isIncluded)
    {
        var link = new TourService(TourId, ServiceId, isIncluded);

        Assert.Equal(TourId, link.TourId);
        Assert.Equal(ServiceId, link.ServiceId);
        Assert.Equal(isIncluded, link.IsIncluded);
    }

    /// <summary>
    /// El reemplazo del conjunto ajusta el vínculo de los que se conservan en vez de
    /// borrarlos y recrearlos, evitando un DELETE + INSERT por cada fila que no cambió.
    /// </summary>
    [Fact]
    public void TourService_SetIncluded_cambia_flag_orden_y_opcional()
    {
        var link = new TourService(TourId, ServiceId, true);

        link.SetIncluded(false, 2, true);

        Assert.False(link.IsIncluded);
        Assert.Equal(2, link.SortOrder);
        Assert.True(link.IsOptional);
    }

    [Fact]
    public void TourService_orden_negativo_se_rechaza()
    {
        var ex = Assert.Throws<DomainException>(() => new TourService(TourId, ServiceId, true, -1));
        Assert.Equal("El orden no puede ser negativo.", ex.Message);
    }

    [Fact]
    public void TourService_valores_por_defecto()
    {
        var link = new TourService(TourId, ServiceId, true);

        Assert.Equal(0, link.SortOrder);
        Assert.False(link.IsOptional);
    }

    [Fact]
    public void TourRecommendation_exige_el_tour()
    {
        var ex = Assert.Throws<DomainException>(() =>
            new TourRecommendation(Guid.Empty, RecommendationId)
        );
        Assert.Equal("El tour es obligatorio.", ex.Message);
    }

    [Fact]
    public void TourRecommendation_exige_la_recomendacion()
    {
        var ex = Assert.Throws<DomainException>(() => new TourRecommendation(TourId, Guid.Empty));
        Assert.Equal("La recomendación es obligatoria.", ex.Message);
    }

    [Fact]
    public void TourRecommendation_conserva_los_ids()
    {
        var link = new TourRecommendation(TourId, RecommendationId);

        Assert.Equal(TourId, link.TourId);
        Assert.Equal(RecommendationId, link.RecommendationId);
    }
}
