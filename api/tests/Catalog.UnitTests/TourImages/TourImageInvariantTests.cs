using Catalog.Domain.Entities;
using Setup.Domain.Exceptions;
using Storage.Domain.ValueObjects;
using Xunit;

namespace Catalog.UnitTests.TourImages;

public sealed class TourImageInvariantTests
{
    private static StoredFile File() =>
        new("https://cdn.test/tours/x/images/a.jpg", "a.jpg", "image/jpeg", 1024);

    [Fact]
    public void Constructor_exige_tour()
    {
        var ex = Assert.Throws<DomainException>(() => new TourImage(Guid.Empty, File(), 0));
        Assert.Equal("El tour es obligatorio.", ex.Message);
    }

    [Fact]
    public void Constructor_rechaza_orden_negativo()
    {
        var ex = Assert.Throws<DomainException>(() => new TourImage(Guid.NewGuid(), File(), -1));
        Assert.Equal("El orden no puede ser negativo.", ex.Message);
    }

    [Fact]
    public void Constructor_exige_url_de_almacenamiento()
    {
        var sinUrl = new StoredFile("   ", "a.jpg");
        var ex = Assert.Throws<DomainException>(() => new TourImage(Guid.NewGuid(), sinUrl, 0));
        Assert.Equal("La imagen no tiene una URL de almacenamiento.", ex.Message);
    }

    [Fact]
    public void Constructor_sella_CreatedAt_y_nace_sin_ser_portada()
    {
        var image = new TourImage(Guid.NewGuid(), File(), 3);

        Assert.NotEqual(default, image.CreatedAt);
        Assert.False(image.IsCover);
        Assert.True(image.IsActive);
        Assert.Equal(3, image.SortOrder);
    }

    [Fact]
    public void MarkAsCover_y_ClearCover_son_idempotentes()
    {
        var image = new TourImage(Guid.NewGuid(), File(), 0);

        image.MarkAsCover();
        var firstTouch = image.UpdatedAt;
        image.MarkAsCover();

        Assert.True(image.IsCover);
        Assert.Equal(firstTouch, image.UpdatedAt);

        image.ClearCover();
        Assert.False(image.IsCover);

        var secondTouch = image.UpdatedAt;
        image.ClearCover();
        Assert.Equal(secondTouch, image.UpdatedAt);
    }

    [Fact]
    public void MoveTo_valida_y_no_toca_UpdatedAt_si_no_cambia()
    {
        var image = new TourImage(Guid.NewGuid(), File(), 2);

        Assert.Throws<DomainException>(() => image.MoveTo(-1));

        image.MoveTo(2);
        Assert.Null(image.UpdatedAt);

        image.MoveTo(5);
        Assert.Equal(5, image.SortOrder);
        Assert.NotNull(image.UpdatedAt);
    }

    [Fact]
    public void StorageBasePath_lleva_el_placeholder_del_tour()
    {
        // El {id} lo sustituye ResolveStoragePath con el Guid que recibe UploadForEntityAsync, que
        // acá es el TourId. Si esta constante cambia, cambia la ruta de todo lo ya subido.
        Assert.Equal("tours/{id}/images", TourImage.StorageBasePath);
    }

    [Fact]
    public void AssignToItineraries_permite_multiples_dias_y_sincroniza_ItineraryId_primario()
    {
        var image = new TourImage(Guid.NewGuid(), File(), 0);
        var day1 = Guid.NewGuid();
        var day2 = Guid.NewGuid();

        image.AssignToItineraries([day1, day2]);

        Assert.Equal(day1, image.ItineraryId);
        Assert.Equal(2, image.Itineraries.Count);
        Assert.Contains(image.Itineraries, x => x.ItineraryId == day1);
        Assert.Contains(image.Itineraries, x => x.ItineraryId == day2);
        Assert.NotNull(image.UpdatedAt);
    }

    [Fact]
    public void AssignToItineraries_vacio_limpia_dias_y_deja_ItineraryId_en_null()
    {
        var day1 = Guid.NewGuid();
        var image = new TourImage(Guid.NewGuid(), File(), 0, day1);

        image.AssignToItineraries([]);

        Assert.Null(image.ItineraryId);
        Assert.Empty(image.Itineraries);
        Assert.NotNull(image.UpdatedAt);
    }

    [Fact]
    public void AddToItinerary_y_RemoveFromItinerary_gestionan_dias_correctamente()
    {
        var image = new TourImage(Guid.NewGuid(), File(), 0);
        var day1 = Guid.NewGuid();
        var day2 = Guid.NewGuid();

        image.AddToItinerary(day1);
        Assert.Equal(day1, image.ItineraryId);
        Assert.Single(image.Itineraries);

        image.AddToItinerary(day2);
        Assert.Equal(2, image.Itineraries.Count);

        image.RemoveFromItinerary(day1);
        Assert.Single(image.Itineraries);
        Assert.Equal(day2, image.ItineraryId);

        image.RemoveFromItinerary(day2);
        Assert.Empty(image.Itineraries);
        Assert.Null(image.ItineraryId);
    }
}
