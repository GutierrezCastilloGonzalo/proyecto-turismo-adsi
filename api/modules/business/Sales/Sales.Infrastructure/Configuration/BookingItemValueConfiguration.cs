using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sales.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Sales.Infrastructure.Configuration;

public sealed class BookingItemValueConfiguration : BaseEntityConfiguration<BookingItemValue>
{
    protected override void ConfigureEntity(EntityTypeBuilder<BookingItemValue> builder)
    {
        builder.ToTable("booking_item_values", "sales");

        builder
            .HasOne(x => x.BookingItem)
            .WithMany()
            .HasForeignKey(x => x.BookingItemId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("booking_item_values_item_fkey");

        builder
            .HasOne(x => x.TourAttributeValue)
            .WithMany()
            .HasForeignKey(x => x.TourAttributeValueId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("booking_item_values_value_fkey");

        builder.Property(x => x.ValueLabel).HasMaxLength(150).IsRequired();

        // Un solo valor por eje: no se puede elegir "vegano" y "celíaco" a la vez.
        builder
            .HasIndex(x => new { x.BookingItemId, x.VariantAttributeId })
            .IsUnique()
            .HasFilter("\"IsActive\" = TRUE");
    }
}
