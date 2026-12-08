using Microsoft.EntityFrameworkCore;
using Passengers.Domain.Entities;
using Passengers.Infrastructure.Repositories;
using Xunit;

namespace Passengers.IntegrationTests;

/// <summary>
/// El roster contra Postgres real.
/// </summary>
[Collection(nameof(PassengersCollection))]
public sealed class RosterSqlTests(PassengersFixture fixture)
{
    private async Task<Passenger> AddPassengerAsync(Guid bookingId, string name)
    {
        await using var db = fixture.CreateContext();
        var passenger = new Passenger(bookingId, name);
        db.Set<Passenger>().Add(passenger);
        await db.SaveChangesAsync();
        return passenger;
    }

    [Fact]
    public async Task Roster_DevuelveCupoYConteoPorReserva()
    {
        var seeded = await fixture.SeedBookingWithLinesAsync(2, 1);
        await AddPassengerAsync(seeded.BookingId, "Laura Bennett");

        await using var db = fixture.CreateContext();
        var repo = new PassengerRepository(db);

        var info = await repo.FindBookingInfoAsync(seeded.BookingId);
        var loadedCount = await repo.CountActiveByBookingAsync(seeded.BookingId);
        var all = await repo.ListByBookingAsync(seeded.BookingId);

        Assert.NotNull(info);
        Assert.Equal(1, loadedCount);
        Assert.Single(all);
    }

    /// <summary>Un pasajero archivado libera su cupo: deja de contar en el total.</summary>
    [Fact]
    public async Task Roster_NoCuentaLosArchivados()
    {
        var seeded = await fixture.SeedBookingWithLinesAsync(2);
        var passenger = await AddPassengerAsync(seeded.BookingId, "Se archiva");

        await using (var db = fixture.CreateContext())
        {
            var entity = await db.Set<Passenger>().FirstAsync(x => x.Id == passenger.Id);
            entity.Deactivate();
            await db.SaveChangesAsync();
        }

        await using var read = fixture.CreateContext();
        var repo = new PassengerRepository(read);

        Assert.Equal(0, await repo.CountActiveByBookingAsync(seeded.BookingId));
        var all = await repo.ListByBookingAsync(seeded.BookingId);
        Assert.Single(all);
        Assert.False(all[0].IsActive);
    }
}
