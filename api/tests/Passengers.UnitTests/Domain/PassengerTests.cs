using Passengers.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Passengers.UnitTests.Domain;

public sealed class PassengerTests
{
    private static readonly Guid BookingId = Guid.NewGuid();

    private static Passenger New(string fullName = "Laura Bennett") => new(BookingId, fullName);

    // ── Alta ────────────────────────────────────────────────────────────────

    [Fact]
    public void Create_SoloNecesitaElNombre()
    {
        var passenger = New("  Laura Bennett  ");

        Assert.Equal("Laura Bennett", passenger.FullName);
        Assert.Equal(BookingId, passenger.BookingId);
        Assert.True(passenger.IsActive);
        Assert.Null(passenger.DocumentNumber);
        Assert.Null(passenger.BirthDate);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Falla_SiElNombreEstaEnBlanco(string fullName) =>
        Assert.Throws<DomainException>(() => new Passenger(BookingId, fullName));

    [Fact]
    public void Create_Falla_SinReserva() =>
        Assert.Throws<DomainException>(() => new Passenger(Guid.Empty, "Laura"));

    [Fact]
    public void Create_Falla_SiElNombreEsDemasiadoLargo() =>
        Assert.Throws<DomainException>(() =>
            new Passenger(BookingId, new string('a', Passenger.FullNameMaxLength + 1))
        );

    // ── "Pendiente de datos" ────────────────────────────────────────────────

    [Fact]
    public void RecienCreado_NoEstaCompleto() => Assert.False(New().IsComplete);

    [Fact]
    public void EstaCompleto_CuandoTieneTodoLoDelManifiesto()
    {
        var passenger = New();

        passenger.UpdateIdentity(
            "Laura Bennett",
            nationality: "PE",
            documentType: "DNI",
            documentNumber: "87654321",
            birthDate: new DateOnly(1990, 5, 2)
        );

        Assert.True(passenger.IsComplete);
    }

    [Fact]
    public void NoEstaCompleto_SiLeFaltaLaNacionalidad()
    {
        var passenger = New();

        passenger.UpdateIdentity(
            "Laura Bennett",
            nationality: null,
            documentType: "DNI",
            documentNumber: "87654321",
            birthDate: new DateOnly(1990, 5, 2)
        );

        Assert.False(passenger.IsComplete);
    }

    [Fact]
    public void NoEstaCompleto_SiLeFaltaLaFechaDeNacimiento()
    {
        var passenger = New();

        passenger.UpdateIdentity("Laura", "PE", "DNI", "87654321", birthDate: null);

        Assert.False(passenger.IsComplete);
    }

    // ── Documento: tipo y número van juntos ─────────────────────────────────

    [Fact]
    public void Identidad_Falla_SiHayNumeroSinTipo() =>
        Assert.Throws<DomainException>(() =>
            New()
                .UpdateIdentity(
                    "Laura",
                    "PE",
                    documentType: null,
                    documentNumber: "12345678",
                    birthDate: null
                )
        );

    [Fact]
    public void Identidad_Falla_SiHayTipoSinNumero() =>
        Assert.Throws<DomainException>(() =>
            New()
                .UpdateIdentity(
                    "Laura",
                    "PE",
                    documentType: "DNI",
                    documentNumber: null,
                    birthDate: null
                )
        );

    [Fact]
    public void Identidad_AceptaQueNoHayaNinguno()
    {
        var passenger = New();

        passenger.UpdateIdentity(
            "Laura",
            "PE",
            documentType: null,
            documentNumber: null,
            birthDate: null
        );

        Assert.Null(passenger.DocumentType);
        Assert.Null(passenger.DocumentNumber);
    }

    /// <summary>Un tipo en blanco no es "hay tipo": cuenta como ausente, igual que en la base.</summary>
    [Fact]
    public void Identidad_TrataElBlancoComoAusente() =>
        Assert.Throws<DomainException>(() =>
            New()
                .UpdateIdentity(
                    "Laura",
                    "PE",
                    documentType: "   ",
                    documentNumber: "12345678",
                    birthDate: null
                )
        );

    // ── Fecha de nacimiento ─────────────────────────────────────────────────

    [Fact]
    public void Identidad_Falla_SiLaFechaDeNacimientoEsFutura()
    {
        var manana = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(1));

        Assert.Throws<DomainException>(() =>
            New().UpdateIdentity("Laura", "PE", "DNI", "87654321", manana)
        );
    }

    [Fact]
    public void Identidad_AceptaQueSeaHoy()
    {
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow.Date);
        var passenger = New();

        passenger.UpdateIdentity("Bebé", "PE", "DNI", "87654321", hoy);

        Assert.Equal(hoy, passenger.BirthDate);
    }

    // ── Normalización ───────────────────────────────────────────────────────

    [Fact]
    public void Identidad_GuardaNuloEnVezDeCadenaVacia()
    {
        var passenger = New();

        passenger.UpdateIdentity(
            "Laura",
            nationality: "   ",
            documentType: null,
            documentNumber: null,
            birthDate: null
        );

        Assert.Null(passenger.Nationality);
    }

    [Fact]
    public void Identidad_RecortaLosEspacios()
    {
        var passenger = New();

        passenger.UpdateIdentity("Laura", "  PE  ", "  DNI  ", "  87654321  ", null);

        Assert.Equal("PE", passenger.Nationality);
        Assert.Equal("DNI", passenger.DocumentType);
        Assert.Equal("87654321", passenger.DocumentNumber);
    }

    // ── Logística ───────────────────────────────────────────────────────────

    [Fact]
    public void Logistica_GuardaLoQueElGuiaNecesita()
    {
        var passenger = New();

        passenger.UpdateLogistics(
            pickupLocation: "Hotel Urubamba",
            dietaryRestrictions: "Vegano",
            medicalNotes: "Asma",
            emergencyContactName: "Ana Bennett",
            emergencyContactPhone: "+51 999 888 777"
        );

        Assert.Equal("Hotel Urubamba", passenger.PickupLocation);
        Assert.Equal("Vegano", passenger.DietaryRestrictions);
        Assert.Equal("Asma", passenger.MedicalNotes);
        Assert.Equal("Ana Bennett", passenger.EmergencyContactName);
        Assert.Equal("+51 999 888 777", passenger.EmergencyContactPhone);
    }

    /// <summary>La logística no hace a un pasajero "completo": el manifiesto pide documento.</summary>
    [Fact]
    public void Logistica_NoAlcanzaParaEstarCompleto()
    {
        var passenger = New();

        passenger.UpdateLogistics("Hotel Urubamba", "Vegano", null, null, null);

        Assert.False(passenger.IsComplete);
    }

    [Fact]
    public void Logistica_Falla_SiElPuntoDeRecojoEsDemasiadoLargo() =>
        Assert.Throws<DomainException>(() =>
            New()
                .UpdateLogistics(
                    new string('a', Passenger.PickupLocationMaxLength + 1),
                    null,
                    null,
                    null,
                    null
                )
        );

    // ── Archivar ────────────────────────────────────────────────────────────

    [Fact]
    public void Archivar_Y_Reactivar_AlternanLaBandera()
    {
        var passenger = New();

        passenger.Deactivate();
        Assert.False(passenger.IsActive);

        passenger.Activate();
        Assert.True(passenger.IsActive);
    }
}
