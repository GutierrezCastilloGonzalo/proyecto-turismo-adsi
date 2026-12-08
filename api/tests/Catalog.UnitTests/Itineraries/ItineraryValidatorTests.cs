using Catalog.Application.Itineraries.Commands;
using Xunit;

namespace Catalog.UnitTests.Itineraries;

public sealed class ItineraryValidatorTests
{
    private readonly CreateItineraryCommandValidator _create = new();
    private readonly UpdateItineraryCommandValidator _update = new();
    private readonly DeleteItineraryCommandValidator _delete = new();

    private static readonly Guid TourId = Guid.NewGuid();
    private static readonly Guid Id = Guid.NewGuid();

    [Fact]
    public void Create_con_datos_validos_pasa()
    {
        var command = new CreateItineraryCommand(TourId, 1, "Cusco – Valle Sagrado", "Recojo 6am.");

        Assert.True(_create.Validate(command).IsValid);
    }

    [Fact]
    public void Create_acepta_descripcion_nula()
    {
        var command = new CreateItineraryCommand(TourId, 1, "Día libre", null);

        Assert.True(_create.Validate(command).IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Create_rechaza_dia_no_positivo(int dayNumber)
    {
        var command = new CreateItineraryCommand(TourId, dayNumber, "Título", null);

        Assert.False(_create.Validate(command).IsValid);
    }

    [Fact]
    public void Create_rechaza_tour_vacio()
    {
        var command = new CreateItineraryCommand(Guid.Empty, 1, "Título", null);

        Assert.False(_create.Validate(command).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rechaza_titulo_vacio(string title)
    {
        var command = new CreateItineraryCommand(TourId, 1, title, null);

        Assert.False(_create.Validate(command).IsValid);
    }

    /// <summary>2000 es el ancho real de i18n.entity_translations.value, donde termina el texto.</summary>
    [Fact]
    public void Create_rechaza_texto_de_mas_de_2000()
    {
        var largo = new string('a', 2001);

        Assert.False(_create.Validate(new CreateItineraryCommand(TourId, 1, largo, null)).IsValid);
        Assert.False(
            _create.Validate(new CreateItineraryCommand(TourId, 1, "Título", largo)).IsValid
        );
    }

    [Fact]
    public void Update_con_datos_validos_pasa()
    {
        var command = new UpdateItineraryCommand(TourId, Id, 2, "Machu Picchu", null);

        Assert.True(_update.Validate(command).IsValid);
    }

    [Fact]
    public void Update_rechaza_id_vacio()
    {
        var command = new UpdateItineraryCommand(TourId, Guid.Empty, 2, "Machu Picchu", null);

        Assert.False(_update.Validate(command).IsValid);
    }

    [Fact]
    public void Update_rechaza_dia_no_positivo()
    {
        var command = new UpdateItineraryCommand(TourId, Id, 0, "Machu Picchu", null);

        Assert.False(_update.Validate(command).IsValid);
    }

    [Fact]
    public void Delete_exige_tour_e_id()
    {
        Assert.True(_delete.Validate(new DeleteItineraryCommand(TourId, Id)).IsValid);
        Assert.False(_delete.Validate(new DeleteItineraryCommand(Guid.Empty, Id)).IsValid);
        Assert.False(_delete.Validate(new DeleteItineraryCommand(TourId, Guid.Empty)).IsValid);
    }
}
