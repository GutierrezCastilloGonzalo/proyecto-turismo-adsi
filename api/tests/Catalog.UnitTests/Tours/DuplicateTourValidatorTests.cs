using Catalog.Application.Tours;
using Catalog.Application.Tours.Commands;
using Xunit;

namespace Catalog.UnitTests.Tours;

public sealed class DuplicateTourValidatorTests
{
    private readonly DuplicateTourCommandValidator _validator = new();

    private static readonly Guid TourId = Guid.NewGuid();

    [Fact]
    public void Acepta_todas_las_secciones_conocidas()
    {
        var command = new DuplicateTourCommand(TourId, "Copia", DuplicateTourSections.All);

        Assert.True(_validator.Validate(command).IsValid);
    }

    [Fact]
    public void Rechaza_cuando_falta_la_seccion_de_datos()
    {
        var command = new DuplicateTourCommand(TourId, null, [DuplicateTourSections.Itinerary]);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            e => e.ErrorMessage == "La sección de datos es obligatoria al duplicar un tour."
        );
    }

    [Fact]
    public void Rechaza_una_seccion_desconocida()
    {
        var command = new DuplicateTourCommand(
            TourId,
            null,
            [DuplicateTourSections.Details, "salidas"]
        );

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            e => e.ErrorMessage == "Hay una sección desconocida en la solicitud."
        );
    }
}
