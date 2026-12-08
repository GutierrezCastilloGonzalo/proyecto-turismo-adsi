using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sales.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Sales.Infrastructure.Configuration;

public sealed class BookingItineraryConfiguration : BaseEntityConfiguration<BookingItinerary>
{
    protected override void ConfigureEntity(EntityTypeBuilder<BookingItinerary> builder)
    {
        builder.ToTable(
            "booking_itineraries",
            "sales",
            t => t.HasCheckConstraint("booking_itineraries_day_check", "\"DayNumber\" > 0")
        );

        builder
            .HasOne(x => x.Booking)
            .WithMany()
            .HasForeignKey(x => x.BookingId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("booking_itineraries_booking_fkey");

        // Quitar la línea de tour se lleva sus días; los manuales (null) quedan.
        builder
            .HasOne(x => x.BookingItem)
            .WithMany()
            .HasForeignKey(x => x.BookingItemId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("booking_itineraries_item_fkey");

        builder.Property(x => x.DayNumber).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(BookingItinerary.TitleMaxLength).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(BookingItinerary.DescriptionMaxLength);
        builder.Property(x => x.IsEdited).IsRequired().HasDefaultValue(false);

        // Único por reserva: la renumeración pasa primero por valores temporales positivos
        // fuera de rango (1_000_000 + i) para no chocar acá.
        builder.HasIndex(x => new { x.BookingId, x.DayNumber }).IsUnique();
        builder.HasIndex(x => x.BookingItemId);
    }
}
