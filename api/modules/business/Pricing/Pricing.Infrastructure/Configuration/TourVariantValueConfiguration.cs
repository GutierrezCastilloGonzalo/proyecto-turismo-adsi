using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pricing.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Pricing.Infrastructure.Configuration;

public sealed class TourVariantValueConfiguration : BaseEntityConfiguration<TourVariantValue>
{
    protected override void ConfigureEntity(EntityTypeBuilder<TourVariantValue> builder)
    {
        builder.ToTable("tour_variant_values", "pricing");

        builder
            .HasOne(x => x.TourVariant)
            .WithMany()
            .HasForeignKey(x => x.TourVariantId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("tour_variant_values_variant_fkey");

        builder
            .HasOne(x => x.TourAttributeValue)
            .WithMany()
            .HasForeignKey(x => x.TourAttributeValueId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("tour_variant_values_tour_value_fkey");

        builder
            .HasOne(x => x.VariantAttribute)
            .WithMany()
            .HasForeignKey(x => x.VariantAttributeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("tour_variant_values_attribute_fkey");

        // Una variante no puede llevar dos valores del mismo eje (SHARED y PRIVATE a la vez).
        builder
            .HasIndex(x => new { x.TourVariantId, x.VariantAttributeId })
            .IsUnique()
            .HasFilter("\"IsActive\" = TRUE");

        builder.HasIndex(x => x.TourAttributeValueId);
    }
}
