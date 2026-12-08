using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pricing.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Pricing.Infrastructure.Configuration;

public sealed class VariantPriceTierConfiguration : BaseEntityConfiguration<VariantPriceTier>
{
    protected override void ConfigureEntity(EntityTypeBuilder<VariantPriceTier> builder)
    {
        builder.ToTable(
            "variant_price_tiers",
            "pricing",
            t =>
            {
                t.HasCheckConstraint(
                    "variant_price_tiers_pax_check",
                    "\"MinPax\" > 0 AND \"MaxPax\" >= \"MinPax\""
                );
                t.HasCheckConstraint("variant_price_tiers_price_check", "\"PricePerPax\" >= 0");
            }
        );

        builder
            .HasOne(x => x.TourVariant)
            .WithMany()
            .HasForeignKey(x => x.TourVariantId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("variant_price_tiers_variant_fkey");

        builder.Property(x => x.PricePerPax).HasPrecision(12, 2).IsRequired();
        builder.Property(x => x.MinPax).IsRequired();
        builder.Property(x => x.MaxPax).IsRequired();

        builder.HasIndex(x => new { x.TourVariantId, x.MinPax });
    }
}
