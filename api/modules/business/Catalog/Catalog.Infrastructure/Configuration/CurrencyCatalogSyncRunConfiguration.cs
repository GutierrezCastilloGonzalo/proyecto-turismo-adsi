using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Persistence;

namespace Catalog.Infrastructure.Configuration;

public sealed class CurrencyCatalogSyncRunConfiguration
    : BaseEntityConfiguration<CurrencyCatalogSyncRun>
{
    protected override void ConfigureEntity(EntityTypeBuilder<CurrencyCatalogSyncRun> builder)
    {
        builder.ToTable("currency_catalog_sync_runs", "catalog");

        builder.Property(x => x.Trigger).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Mode).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.SourceUrl).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Fingerprint).HasMaxLength(64);
        builder.Property(x => x.ErrorSummary).HasMaxLength(2000);

        builder.HasIndex(x => x.StartedAt);
        builder.HasIndex(x => x.Status);
    }
}
