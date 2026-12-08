using Catalog.Application.TourImages.Dtos;
using Catalog.Domain.Entities;
using Storage.Domain.ValueObjects;
using Xunit;

namespace Catalog.UnitTests.TourImages;

public sealed class TourImageResponseMapperTests
{
    private static TourImage Image() =>
        new(
            Guid.NewGuid(),
            new StoredFile(
                "https://cdn.test/tours/x/images/a.jpg",
                "playa.jpg",
                "image/jpeg",
                2048,
                DateTimeOffset.UnixEpoch
            ),
            2
        );

    [Fact]
    public void ToResponse_aplana_el_StoredFile_y_deja_el_alt_en_null()
    {
        var response = Image().ToResponse();

        Assert.Equal("https://cdn.test/tours/x/images/a.jpg", response.Url);
        Assert.Equal("playa.jpg", response.FileName);
        Assert.Equal("image/jpeg", response.ContentType);
        Assert.Equal(2048, response.Size);
        Assert.Equal(DateTimeOffset.UnixEpoch, response.UploadedAt);
        Assert.Equal(2, response.SortOrder);
        Assert.False(response.IsCover);
        // El texto se compone aparte: la entidad no lo tiene.
        Assert.Null(response.AltText);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void WithAltText_colapsa_el_blanco_a_null(string? raw)
    {
        Assert.Null(Image().ToResponse().WithAltText(raw).AltText);
    }

    [Fact]
    public void WithAltText_recorta_los_bordes()
    {
        Assert.Equal("Playa", Image().ToResponse().WithAltText("  Playa  ").AltText);
    }

    [Fact]
    public void Compose_deja_la_respuesta_intacta_si_no_hay_fila()
    {
        var response = Image().ToResponse().WithAltText("Playa");
        var composed = response.Compose(new Dictionary<Guid, string?>());

        Assert.Equal("Playa", composed.AltText);
    }

    [Fact]
    public void ToResponse_mapea_itineraries_a_itinerary_ids()
    {
        var image = Image();
        var day1 = Guid.NewGuid();
        var day2 = Guid.NewGuid();
        image.AssignToItineraries([day1, day2]);

        var response = image.ToResponse();

        Assert.Equal(day1, response.ItineraryId);
        Assert.NotNull(response.ItineraryIds);
        Assert.Equal(2, response.ItineraryIds.Count);
        Assert.Contains(day1, response.ItineraryIds);
        Assert.Contains(day2, response.ItineraryIds);
    }
}
