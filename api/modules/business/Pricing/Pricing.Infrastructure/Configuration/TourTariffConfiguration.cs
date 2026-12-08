using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Pricing.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Pricing.Infrastructure.Configuration;

public sealed class TourTariffConfiguration : BaseEntityConfiguration<TourTariff>
{
    protected override void ConfigureEntity(EntityTypeBuilder<TourTariff> builder)
    {
        builder.ToTable(
            "tour_tariffs",
            "pricing",
            t =>
            {
                t.HasCheckConstraint("tour_tariffs_base_price_check", "\"BasePrice\" >= 0");
                t.HasCheckConstraint(
                    "tour_tariffs_base_price_source_check",
                    "\"BasePriceSource\" IN ('Manual', 'Calculated')"
                );
            }
        );

        builder
            .HasOne(x => x.Tour)
            .WithMany()
            .HasForeignKey(x => x.TourId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("tour_tariffs_tour_fkey");

        builder
            .HasOne(x => x.Currency)
            .WithMany()
            .HasForeignKey(x => x.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("tour_tariffs_currency_fkey");

        builder.Property(x => x.BasePrice).HasPrecision(12, 2).IsRequired();
        builder.Property(x => x.CalculatedBasePrice).HasPrecision(12, 2);
        builder
            .Property(x => x.BasePriceSource)
            .HasMaxLength(20)
            .HasDefaultValue(TourTariff.BasePriceSources.Manual)
            .IsRequired();

        builder.HasIndex(x => x.TourId).IsUnique().HasFilter("\"IsActive\" = TRUE");
        builder.HasIndex(x => x.CurrencyId);
    }
}
