using Sales.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Sales.UnitTests.Domain;

public sealed class BookingStatusTests
{
    [Fact]
    public void ReversalReason_WithBlank_ThrowsDomainException()
    {
        var ex = Assert.Throws<DomainException>(() => new ReversalReason("   "));

        Assert.Equal("El motivo es obligatorio.", ex.Message);
    }

    [Fact]
    public void ReversalReason_Rename_Trims()
    {
        var reason = new ReversalReason("  Error del asesor  ");

        Assert.Equal("Error del asesor", reason.Name);

        reason.Rename("Duplicada");

        Assert.Equal("Duplicada", reason.Name);
    }

    [Fact]
    public void Transition_SameFromAndTo_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            BookingStatusTransition.Record(Guid.NewGuid(), "CONFIRMED", "CONFIRMED", Guid.NewGuid())
        );
    }

    [Fact]
    public void Transition_WithDetailTooLong_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            BookingStatusTransition.Record(
                Guid.NewGuid(),
                "CONFIRMED",
                "QUOTE",
                Guid.NewGuid(),
                detail: new string('x', BookingStatusTransition.DetailMaxLength + 1)
            )
        );
    }

    [Fact]
    public void Transition_Record_SetsFields()
    {
        var bookingId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var reasonId = Guid.NewGuid();

        var t = BookingStatusTransition.Record(
            bookingId,
            "CONFIRMED",
            "QUOTE",
            accountId,
            reasonId,
            "  error del asesor  ",
            """{"annulledHolders":1}"""
        );

        Assert.Equal(bookingId, t.BookingId);
        Assert.Equal("CONFIRMED", t.FromStatus);
        Assert.Equal("QUOTE", t.ToStatus);
        Assert.Equal(reasonId, t.ReasonId);
        Assert.Equal("error del asesor", t.Detail);
        Assert.Equal(accountId, t.CreatedByAccountId);
        Assert.NotNull(t.SnapshotJson);
    }
}
