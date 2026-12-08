using Catalog.Application.TourServices.Commands;
using Xunit;

namespace Catalog.UnitTests.TourLinks;

public sealed class SetTourServicesValidatorTests
{
    private readonly SetTourServicesCommandValidator _validator = new();

    private static readonly Guid TourId = Guid.NewGuid();
    private static readonly Guid ServiceA = Guid.NewGuid();
    private static readonly Guid ServiceB = Guid.NewGuid();

    [Fact]
    public void Acepta_una_lista_valida()
    {
        var command = new SetTourServicesCommand(
            TourId,
            [new TourServiceLink(ServiceA, true), new TourServiceLink(ServiceB, false)]
        );

        Assert.True(_validator.Validate(command).IsValid);
    }

    /// <summary>Vaciar la lista es la forma de dejar un tour sin inclusiones. No es un error.</summary>
    [Fact]
    public void Acepta_la_lista_vacia()
    {
        var command = new SetTourServicesCommand(TourId, []);

        Assert.True(_validator.Validate(command).IsValid);
    }

    [Fact]
    public void Rechaza_el_tour_vacio()
    {
        var command = new SetTourServicesCommand(Guid.Empty, [new TourServiceLink(ServiceA, true)]);

        Assert.False(_validator.Validate(command).IsValid);
    }

    [Fact]
    public void Rechaza_un_servicio_vacio()
    {
        var command = new SetTourServicesCommand(TourId, [new TourServiceLink(Guid.Empty, true)]);

        Assert.False(_validator.Validate(command).IsValid);
    }

    /// <summary>
    /// El mismo id dos veces con isIncluded opuesto es una contradicción. Deduplicar quedándose con
    /// uno sería adivinar cuál quiso decir quien llamó, así que se rechaza.
    /// </summary>
    [Fact]
    public void Rechaza_servicios_repetidos()
    {
        var command = new SetTourServicesCommand(
            TourId,
            [new TourServiceLink(ServiceA, true), new TourServiceLink(ServiceA, false)]
        );

        var result = _validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(
            result.Errors,
            e => e.ErrorMessage == "Hay servicios repetidos en la lista."
        );
    }
}
