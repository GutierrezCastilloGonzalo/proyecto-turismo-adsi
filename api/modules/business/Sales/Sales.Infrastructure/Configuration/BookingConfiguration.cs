using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sales.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Sales.Infrastructure.Configuration;

public sealed class BookingConfiguration : BaseEntityConfiguration<Booking>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable(
            "bookings",
            "sales",
            t =>
            {
                t.HasCheckConstraint(
                    "bookings_status_check",
                    "\"Status\" IN ('QUOTE', 'CONFIRMED', 'CANCELLED')"
                );
                t.HasCheckConstraint("bookings_pax_count_check", "\"PaxCount\" > 0");
            }
        );

        builder
            .HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("bookings_customer_fkey");

        builder
            .HasOne(x => x.Seller)
            .WithMany()
            .HasForeignKey(x => x.SellerId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("bookings_seller_fkey");

        builder
            .HasOne(x => x.Language)
            .WithMany()
            .HasForeignKey(x => x.LanguageId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("bookings_language_fkey");

        builder.Property(x => x.Code).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(Booking.NameMaxLength).IsRequired();
        builder.Property(x => x.NameIsCustom).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.MainCurrency).HasMaxLength(3).IsRequired();
        builder.Property(x => x.PaxCount).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder.Property(x => x.TotalAmount).HasPrecision(12, 2).IsRequired();

        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => x.CustomerId);
        builder.HasIndex(x => x.SellerId);
        builder.HasIndex(x => x.Status);
    }
}
