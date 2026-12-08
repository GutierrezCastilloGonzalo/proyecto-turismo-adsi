using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pricing.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Pricing.Infrastructure.Configuration;

public sealed class VariantAttributeConfiguration : BaseEntityConfiguration<VariantAttribute>
{
    protected override void ConfigureEntity(EntityTypeBuilder<VariantAttribute> builder)
    {
        builder.ToTable("variant_attributes", "pricing");

        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();

        builder.HasIndex(x => x.Code).IsUnique().HasFilter("\"IsActive\" = TRUE");
    }
}
