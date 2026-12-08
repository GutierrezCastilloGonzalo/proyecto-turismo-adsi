using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pricing.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Pricing.Infrastructure.Configuration;

public sealed class VariantAttributeValueConfiguration
    : BaseEntityConfiguration<VariantAttributeValue>
{
    protected override void ConfigureEntity(EntityTypeBuilder<VariantAttributeValue> builder)
    {
        builder.ToTable("variant_attribute_values", "pricing");

        builder
            .HasOne(x => x.VariantAttribute)
            .WithMany()
            .HasForeignKey(x => x.VariantAttributeId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("variant_attribute_values_attribute_fkey");

        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();

        builder
            .HasIndex(x => new { x.VariantAttributeId, x.Code })
            .IsUnique()
            .HasFilter("\"IsActive\" = TRUE");
    }
}
