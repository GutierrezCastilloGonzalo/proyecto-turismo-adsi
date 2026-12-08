using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pricing.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Pricing.Infrastructure.Configuration;

public sealed class TourAttributeValueConfiguration : BaseEntityConfiguration<TourAttributeValue>
{
    protected override void ConfigureEntity(EntityTypeBuilder<TourAttributeValue> builder)
    {
        builder.ToTable("tour_attribute_values", "pricing");

        builder
            .HasOne(x => x.TourAttributeLine)
            .WithMany()
            .HasForeignKey(x => x.TourAttributeLineId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("tour_attribute_values_line_fkey");

        builder
            .HasOne(x => x.VariantAttributeValue)
            .WithMany()
            .HasForeignKey(x => x.VariantAttributeValueId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("tour_attribute_values_value_fkey");

        // Sin check de no-negativo: un valor puede abaratar (estudiante −10).
        builder.Property(x => x.PriceExtra).HasPrecision(12, 2).IsRequired();

        builder
            .HasIndex(x => new { x.TourAttributeLineId, x.VariantAttributeValueId })
            .IsUnique()
            .HasFilter("\"IsActive\" = TRUE");
    }
}
