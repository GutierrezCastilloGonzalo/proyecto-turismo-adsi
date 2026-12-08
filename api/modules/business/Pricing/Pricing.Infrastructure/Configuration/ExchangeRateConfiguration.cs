using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pricing.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Pricing.Infrastructure.Configuration;

public sealed class ExchangeRateConfiguration : BaseEntityConfiguration<ExchangeRate>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ExchangeRate> builder)
    {
        builder.ToTable(
            "exchange_rates",
            "pricing",
            t =>
            {
                t.HasCheckConstraint(
                    "exchange_rates_currencies_check",
                    "\"BaseCurrencyId\" <> \"TargetCurrencyId\""
                );
                t.HasCheckConstraint("exchange_rates_buy_rate_check", "\"BuyRate\" > 0");
                t.HasCheckConstraint("exchange_rates_sell_rate_check", "\"SellRate\" > 0");
            }
        );

        builder.Property(x => x.RateDate).HasColumnType("date").IsRequired();
        builder.Property(x => x.BaseCurrencyId).IsRequired();
        builder.Property(x => x.TargetCurrencyId).IsRequired();
        builder.Property(x => x.BuyRate).HasPrecision(12, 6).IsRequired();
        builder.Property(x => x.SellRate).HasPrecision(12, 6).IsRequired();

        builder
            .HasOne(x => x.BaseCurrency)
            .WithMany()
            .HasForeignKey(x => x.BaseCurrencyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("exchange_rates_base_currency_fkey");

        builder
            .HasOne(x => x.TargetCurrency)
            .WithMany()
            .HasForeignKey(x => x.TargetCurrencyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("exchange_rates_target_currency_fkey");

        builder
            .HasIndex(x => new
            {
                x.RateDate,
                x.BaseCurrencyId,
                x.TargetCurrencyId,
            })
            .IsUnique()
            .HasFilter("\"IsActive\" = TRUE");

        builder.HasIndex(x => x.BaseCurrencyId);
        builder.HasIndex(x => x.TargetCurrencyId);
        builder.HasIndex(x => x.RateDate);
    }
}
