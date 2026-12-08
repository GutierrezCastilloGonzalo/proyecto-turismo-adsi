using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pricing.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Pricing.Infrastructure.Configuration;

public sealed class ExchangeRateSyncRunConfiguration : BaseEntityConfiguration<ExchangeRateSyncRun>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ExchangeRateSyncRun> builder)
    {
        builder.ToTable("exchange_rate_sync_runs", "pricing");

        builder.Property(x => x.Trigger).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Mode).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.SourceName).HasMaxLength(30).IsRequired();
        builder.Property(x => x.SourceUrl).HasMaxLength(500).IsRequired();
        builder.Property(x => x.FromDate).HasColumnType("date").IsRequired();
        builder.Property(x => x.ToDate).HasColumnType("date").IsRequired();
        builder.Property(x => x.Fingerprint).HasMaxLength(64);
        builder.Property(x => x.ErrorSummary).HasMaxLength(2000);

        builder
            .HasOne<Currency>()
            .WithMany()
            .HasForeignKey(x => x.BaseCurrencyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("exchange_rate_sync_runs_base_currency_fkey");

        builder
            .HasOne<Currency>()
            .WithMany()
            .HasForeignKey(x => x.TargetCurrencyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("exchange_rate_sync_runs_target_currency_fkey");

        builder.HasIndex(x => x.StartedAt);
        builder.HasIndex(x => x.Status);
        builder.HasIndex(x => new { x.BaseCurrencyId, x.TargetCurrencyId });
    }
}
