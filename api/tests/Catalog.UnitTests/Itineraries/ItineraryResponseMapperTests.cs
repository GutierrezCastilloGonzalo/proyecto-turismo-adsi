using Catalog.Application.Itineraries.Dtos;
using Xunit;

namespace Catalog.UnitTests.Itineraries;

/// <summary>
/// Fija el contrato de WithText: null y "" no son intercambiables en otras capas, pero acá sí
/// tienen que converger, porque null es la señal de "no hay fila i18n" y una edición descuidada
/// podría devolver "" en su lugar sin que nada más lo note.
/// </summary>
public sealed class ItineraryResponseMapperTests
{
    private static ItineraryResponse Blank() =>
        new(Guid.NewGuid(), Guid.NewGuid(), 1, null, null, true, DateTimeOffset.UtcNow, null, null);

    [Fact]
    public void Title_y_Description_nulos_se_mantienen_nulos()
    {
        var response = Blank().WithText(null, null);

        Assert.Null(response.Title);
        Assert.Null(response.Description);
    }

    [Fact]
    public void Title_y_Description_de_solo_espacios_se_convierten_en_null_no_en_cadena_vacia()
    {
        var response = Blank().WithText("   ", "\t\n ");

        Assert.Null(response.Title);
        Assert.Null(response.Description);
    }

    [Fact]
    public void Title_y_Description_con_espacios_en_los_bordes_se_recortan()
    {
        var response = Blank().WithText("  Día 1  ", "  Llegada a Cusco  ");

        Assert.Equal("Día 1", response.Title);
        Assert.Equal("Llegada a Cusco", response.Description);
    }
}
