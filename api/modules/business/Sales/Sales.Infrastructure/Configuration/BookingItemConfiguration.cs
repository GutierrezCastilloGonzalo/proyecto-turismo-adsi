using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sales.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Sales.Infrastructure.Configuration;

public sealed class BookingItemConfiguration : BaseEntityConfiguration<BookingItem>
{
    protected override void ConfigureEntity(EntityTypeBuilder<BookingItem> builder)
    {
        builder.ToTable(
            "booking_items",
            "sales",
            t =>
            {
                t.HasCheckConstraint(
                    "booking_items_tour_variant_check",
                    "\"TourVariantId\" IS NOT NULL"
                );
                t.HasCheckConstraint("booking_items_quantity_check", "\"Quantity\" > 0");
            }
        );

        builder
            .HasOne(x => x.Booking)
            .WithMany()
            .HasForeignKey(x => x.BookingId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("booking_items_booking_fkey");

        builder
            .HasOne(x => x.Tour)
            .WithMany()
            .HasForeignKey(x => x.TourId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("booking_items_tour_fkey");

        builder
            .HasOne(x => x.TourVariant)
            .WithMany()
            .HasForeignKey(x => x.TourVariantId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("booking_items_tour_variant_fkey");

        builder.Property(x => x.TourName).HasMaxLength(BookingItem.TourNameMaxLength).IsRequired();
        builder.Property(x => x.VariantLabel).HasMaxLength(300);
        builder.Property(x => x.IsCustomized).IsRequired().HasDefaultValue(false);
        builder
            .Property(x => x.CustomizationNotes)
            .HasMaxLength(BookingItem.CustomizationNotesMaxLength);
        builder.Property(x => x.Quantity).IsRequired();
        builder.Property(x => x.OriginalAmount).HasPrecision(12, 2).IsRequired();
        builder.Property(x => x.OriginalCurrency).HasMaxLength(3).IsRequired();
        builder.Property(x => x.UnitAmount).HasPrecision(12, 2).IsRequired();
        builder.Property(x => x.Subtotal).HasPrecision(12, 2).IsRequired();
        builder.Property(x => x.ExchangeRateUsed).HasPrecision(18, 6);
        builder.Property(x => x.SortOrder).IsRequired();

        builder.HasIndex(x => x.BookingId);
        builder.HasIndex(x => new { x.BookingId, x.SortOrder });
        builder.HasIndex(x => x.TourId);
        builder.HasIndex(x => x.TourVariantId);
    }
}
