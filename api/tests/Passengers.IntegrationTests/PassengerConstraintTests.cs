using Microsoft.EntityFrameworkCore;
using Npgsql;
using Passengers.Domain.Entities;
using Xunit;

namespace Passengers.IntegrationTests;

/// <summary>
/// Los CHECK de la tabla. El dominio ya valida lo mismo, pero la base es la última línea: un
/// script de carga o una corrección a mano no pasan por C#.
/// </summary>
[Collection(nameof(PassengersCollection))]
public sealed class PassengerConstraintTests(PassengersFixture fixture)
{
    private static async Task<PostgresException> InsertRawAsync(
        PassengersFixture fixture,
        Guid bookingId,
        string columns,
        string values
    )
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            INSERT INTO passengers."passengers"
                ("Id", "BookingId", "FullName", "IsActive", "CreatedAt"{columns})
            VALUES
                (gen_random_uuid(), @booking, 'Directo a la base', TRUE, NOW(){values})
            """;
        command.Parameters.AddWithValue("booking", bookingId);

        return await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync());
    }

    [Fact]
    public async Task Base_RechazaFechaDeNacimientoFutura()
    {
        var seeded = await fixture.SeedBookingWithLinesAsync(1);

        var ex = await InsertRawAsync(
            fixture,
            seeded.BookingId,
            ", \"BirthDate\"",
            ", CURRENT_DATE + 1"
        );

        Assert.Equal("passengers_birth_date_check", ex.ConstraintName);
    }

    [Fact]
    public async Task Base_RechazaNumeroDeDocumentoSinTipo()
    {
        var seeded = await fixture.SeedBookingWithLinesAsync(1);

        var ex = await InsertRawAsync(
            fixture,
            seeded.BookingId,
            ", \"DocumentNumber\"",
            ", '12345678'"
        );

        Assert.Equal("passengers_document_pair_check", ex.ConstraintName);
    }

    /// <summary>Borrar la reserva se lleva a sus pasajeros.</summary>
    [Fact]
    public async Task BorrarLaReserva_ArrastraSusPasajeros()
    {
        var seeded = await fixture.SeedBookingWithLinesAsync(1);
        var bookingId = seeded.BookingId;

        await using (var db = fixture.CreateContext())
        {
            db.Set<Passenger>().Add(new Passenger(bookingId, "Va a caer"));
            await db.SaveChangesAsync();
        }

        await using (var connection = new NpgsqlConnection(fixture.ConnectionString))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM sales.\"bookings\" WHERE \"Id\" = @id";
            command.Parameters.AddWithValue("id", bookingId);
            await command.ExecuteNonQueryAsync();
        }

        await using var read = fixture.CreateContext();
        Assert.False(
            await read.Set<Passenger>().IgnoreQueryFilters().AnyAsync(x => x.BookingId == bookingId)
        );
    }
}
