using Catalog.Application.TourImages.Commands;
using Xunit;

namespace Catalog.UnitTests.TourImages;

public sealed class TourImageValidatorTests
{
    [Fact]
    public void UpdateAltText_exige_tour_e_imagen()
    {
        var validator = new UpdateTourImageAltTextCommandValidator();

        var result = validator.Validate(
            new UpdateTourImageAltTextCommand(Guid.Empty, Guid.Empty, "Playa")
        );

        Assert.False(result.IsValid);
        Assert.Equal(2, result.Errors.Count);
    }

    [Fact]
    public void UpdateAltText_acepta_null_para_borrar_la_fila()
    {
        var validator = new UpdateTourImageAltTextCommandValidator();

        var result = validator.Validate(
            new UpdateTourImageAltTextCommand(Guid.NewGuid(), Guid.NewGuid(), null)
        );

        Assert.True(result.IsValid);
    }

    [Fact]
    public void UpdateAltText_rechaza_un_alt_mas_largo_que_la_columna()
    {
        var validator = new UpdateTourImageAltTextCommandValidator();

        var result = validator.Validate(
            new UpdateTourImageAltTextCommand(Guid.NewGuid(), Guid.NewGuid(), new string('x', 2001))
        );

        Assert.False(result.IsValid);
    }
}
