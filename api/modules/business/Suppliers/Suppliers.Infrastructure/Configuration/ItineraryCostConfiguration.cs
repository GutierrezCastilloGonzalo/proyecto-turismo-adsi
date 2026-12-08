using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Persistence;
using Suppliers.Domain.Entities;

namespace Suppliers.Infrastructure.Configuration;

public sealed class ItineraryCostConfiguration : BaseEntityConfiguration<ItineraryCost>
{
    protected override void ConfigureEntity(EntityTypeBuilder<ItineraryCost> builder)
    {
        builder.ToTable(
            "itinerary_costs",
            "suppliers",
            t =>
            {
                t.HasCheckConstraint(
                    "itinerary_costs_billing_unit_check",
                    "\"BillingUnit\" IN ('PER_PERSON', 'PER_LOT', 'PER_ROOM_NIGHT', 'PER_NIGHT_FLAT', 'PER_VEHICLE_TRIP', 'FREE')"
                );
                t.HasCheckConstraint(
                    "itinerary_costs_amount_check",
                    "\"UnitPrice\" IS NULL OR \"UnitPrice\" >= 0"
                );
                t.HasCheckConstraint("itinerary_costs_quantity_check", "\"Quantity\" > 0");
                // FREE no factura (precio y moneda null); el resto sí (ambos NOT NULL).
                // Refleja en la BD la misma regla que ItineraryCost.Validate.
                t.HasCheckConstraint(
                    "itinerary_costs_free_amount_check",
                    "(\"BillingUnit\" = 'FREE' AND \"UnitPrice\" IS NULL AND \"CurrencyId\" IS NULL) "
                        + "OR (\"BillingUnit\" != 'FREE' AND \"UnitPrice\" IS NOT NULL AND \"CurrencyId\" IS NOT NULL)"
                );
            }
        );

        builder
            .HasOne(x => x.Itinerary)
            .WithMany()
            .HasForeignKey(x => x.ItineraryId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("itinerary_costs_itinerary_fkey");

        builder
            .HasOne(x => x.Service)
            .WithMany()
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("itinerary_costs_service_fkey");

        builder
            .HasOne(x => x.Supplier)
            .WithMany()
            .HasForeignKey(x => x.SupplierId)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("itinerary_costs_supplier_fkey");

        builder
            .HasOne(x => x.Currency)
            .WithMany()
            .HasForeignKey(x => x.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("itinerary_costs_currency_fkey");

        builder.Property(x => x.BillingUnit).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(12, 2);
        builder.Property(x => x.UnitPrice).HasPrecision(12, 2);
        builder.Ignore(x => x.LineTotal);

        builder.HasIndex(x => x.ItineraryId);
        builder.HasIndex(x => x.ServiceId);
        builder.HasIndex(x => x.SupplierId);
        builder.HasIndex(x => x.CurrencyId);
    }
}
