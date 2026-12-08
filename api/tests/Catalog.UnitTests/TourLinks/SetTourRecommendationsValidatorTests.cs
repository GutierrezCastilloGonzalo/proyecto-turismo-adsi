using Catalog.Application.TourRecommendations.Commands;
using Xunit;

namespace Catalog.UnitTests.TourLinks;

public sealed class SetTourRecommendationsValidatorTests
{
    private readonly SetTourRecommendationsCommandValidator _validator = new();

    private static readonly Guid TourId = Guid.NewGuid();
    private static readonly Guid RecommendationA = Guid.NewGuid();
    private static readonly Guid RecommendationB = Guid.NewGuid();

    [Fact]
    public void Acepta_una_lista_valida()
    {
        var command = new SetTourRecommendationsCommand(TourId, [RecommendationA, RecommendationB]);

        Assert.True(_validator.Validate(command).IsValid);
    }

    /// <summary>Vaciar la lista es la forma de dejar un tour sin recomendaciones.</summary>
    [Fact]
    public void Acepta_la_lista_vacia()
    {
        var command = new SetTourRecommendationsCommand(TourId, []);

        Assert.True(_validator.Validate(command).IsValid);
    }

    [Fact]
    public void Rechaza_el_tour_vacio()
    {
        var command = new SetTourRecommendationsCommand(Guid.Empty, [RecommendationA]);

        Assert.False(_validator.Validate(command).IsValid);
    }

    [Fact]
    public void Rechaza_una_recomendacion_vacia()
    {
        var command = new SetTourRecommendationsCommand(TourId, [Guid.Empty]);

        Assert.False(_validator.Validate(command).IsValid);
    }

    /// <summary>
    /// Acá el repetido no es ambiguo como en servicios, pero se rechaza igual: la regla se lee una
    /// vez y vale para las dos pantallas.
    /// </summary>
    [Fact]
    public void Rechaza_recomendaciones_repetidas()
    {
        var command = new SetTourRecommendationsCommand(TourId, [RecommendationA, RecommendationA]);

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            e => e.ErrorMessage == "Hay recomendaciones repetidas en la lista."
        );
    }
}
