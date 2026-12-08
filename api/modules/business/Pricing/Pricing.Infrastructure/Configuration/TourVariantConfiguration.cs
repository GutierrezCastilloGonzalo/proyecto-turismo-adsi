using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pricing.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Pricing.Infrastructure.Configuration;

public sealed class TourVariantConfiguration : BaseEntityConfiguration<TourVariant>
{
    protected override void ConfigureEntity(EntityTypeBuilder<TourVariant> builder)
    {
        builder.ToTable("tour_variants", "pricing");

        builder
            .HasOne(x => x.Tour)
            .WithMany()
            .HasForeignKey(x => x.TourId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("tour_variants_tour_fkey");

        builder
            .Property(x => x.CombinationSignature)
            .HasMaxLength(TourVariant.SignatureMaxLength)
            .IsRequired();

        // Es la unicidad real de la combinación: un conjunto de filas hijas no se puede indexar.
        builder
            .HasIndex(x => new { x.TourId, x.CombinationSignature })
            .IsUnique()
            .HasFilter("\"IsActive\" = TRUE");
    }
}
