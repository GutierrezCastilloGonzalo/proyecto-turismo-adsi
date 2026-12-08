using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Persistence;

namespace Catalog.Infrastructure.Configuration;

public sealed class CurrencyConfiguration : BaseEntityConfiguration<Currency>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Currency> builder)
    {
        builder.ToTable("currencies", "catalog");

        builder.Property(x => x.Code).HasMaxLength(3).IsRequired();
        builder.Property(x => x.OfficialName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Symbol).HasMaxLength(5).IsRequired();
        builder.Property(x => x.NumericCode).HasMaxLength(3);
        builder.Property(x => x.MinorUnitDigits);
        builder.Property(x => x.IsoStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Classification).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.SourceFingerprint).HasMaxLength(64);
        builder.Property(x => x.NeedsReview).HasDefaultValue(false);
        builder.Property(x => x.IsSalesEnabled).HasDefaultValue(true);

        builder.HasIndex(x => x.Code).IsUnique().HasFilter("\"IsActive\" = TRUE");
        builder.HasIndex(x => x.NumericCode).IsUnique().HasFilter("\"NumericCode\" IS NOT NULL");
        builder.HasIndex(x => x.IsoStatus);
        builder.HasIndex(x => x.IsSalesEnabled);
        builder.HasIndex(x => x.NeedsReview);
    }
}
