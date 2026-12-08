using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pricing.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Pricing.Infrastructure.Configuration;

public sealed class TourAttributeLineConfiguration : BaseEntityConfiguration<TourAttributeLine>
{
    protected override void ConfigureEntity(EntityTypeBuilder<TourAttributeLine> builder)
    {
        builder.ToTable("tour_attribute_lines", "pricing");

        builder
            .HasOne(x => x.Tour)
            .WithMany()
            .HasForeignKey(x => x.TourId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("tour_attribute_lines_tour_fkey");

        // Restrict: un atributo del catálogo global no se borra si algún tour lo está usando.
        builder
            .HasOne(x => x.VariantAttribute)
            .WithMany()
            .HasForeignKey(x => x.VariantAttributeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("tour_attribute_lines_attribute_fkey");

        builder.Property(x => x.CreationMode).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.SortOrder).IsRequired();

        builder
            .HasIndex(x => new { x.TourId, x.VariantAttributeId })
            .IsUnique()
            .HasFilter("\"IsActive\" = TRUE");
    }
}
