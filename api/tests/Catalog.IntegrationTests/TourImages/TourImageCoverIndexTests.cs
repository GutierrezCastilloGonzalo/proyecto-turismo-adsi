using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Storage.Domain.ValueObjects;
using Xunit;

namespace Catalog.IntegrationTests.TourImages;

/// <summary>
/// El índice parcial único es el respaldo de "a lo sumo una portada por tour". Se prueba contra
/// Postgres real y no con EF InMemory, que no aplica índices parciales: pasaría en verde sin probar
/// nada.
/// </summary>
[Collection(nameof(PostgresCollection))]
public sealed class TourImageCoverIndexTests(PostgresFixture fixture)
{
    private static StoredFile File(string name) =>
        new($"https://cdn.test/tours/x/images/{name}", name, "image/jpeg", 1024);

    [Fact]
    public async Task Dos_portadas_en_el_mismo_tour_violan_el_indice()
    {
        await fixture.ResetTourImagesAsync();

        await using var db = fixture.CreateContext();

        var tour = new Tour(3, 2);
        db.Add(tour);

        var first = new TourImage(tour.Id, File("a.jpg"), 0);
        first.MarkAsCover();
        var second = new TourImage(tour.Id, File("b.jpg"), 1);
        second.MarkAsCover();
        db.AddRange(first, second);

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Dos_tours_pueden_tener_su_propia_portada()
    {
        await fixture.ResetTourImagesAsync();

        await using var db = fixture.CreateContext();

        var one = new Tour(3, 2);
        var other = new Tour(5, 4);
        db.AddRange(one, other);

        var coverOne = new TourImage(one.Id, File("a.jpg"), 0);
        coverOne.MarkAsCover();
        var coverOther = new TourImage(other.Id, File("b.jpg"), 0);
        coverOther.MarkAsCover();
        db.AddRange(coverOne, coverOther);

        await db.SaveChangesAsync();

        Assert.Equal(2, await db.Set<TourImage>().CountAsync(x => x.IsCover));
    }

    [Fact]
    public async Task Varias_imagenes_sin_portada_conviven_y_el_orden_no_es_unico()
    {
        await fixture.ResetTourImagesAsync();

        await using var db = fixture.CreateContext();

        var tour = new Tour(3, 2);
        db.Add(tour);
        // Mismo SortOrder a propósito: el índice de apoyo NO es único.
        db.AddRange(
            new TourImage(tour.Id, File("a.jpg"), 0),
            new TourImage(tour.Id, File("b.jpg"), 0)
        );

        await db.SaveChangesAsync();

        Assert.Equal(2, await db.Set<TourImage>().CountAsync(x => x.TourId == tour.Id));
    }
}
