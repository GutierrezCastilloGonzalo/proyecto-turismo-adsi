using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sales.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Sales.Infrastructure.Configuration;

/// <summary>Espejo de ItineraryCostConfiguration: mismas reglas, tabla del paquete.</summary>
public sealed class BookingItineraryCostConfiguration
    : BaseEntityConfiguration<BookingItineraryCost>
{
    protected override void ConfigureEntity(EntityTypeBuilder<BookingItineraryCost> builder)
    {
        builder.ToTable(
            "booking_itinerary_costs",
            "sales",
            t =>
            {
                t.HasCheckConstraint(
                    "booking_itinerary_costs_billing_unit_check",
                    "\"BillingUnit\" IN ('PER_PERSON', 'PER_LOT', 'PER_ROOM_NIGHT', 'PER_NIGHT_FLAT', 'PER_VEHICLE_TRIP', 'FREE')"
                );
                t.HasCheckConstraint(
                    "booking_itinerary_costs_amount_check",
                    "\"UnitPrice\" IS NULL OR \"UnitPrice\" >= 0"
                );
                t.HasCheckConstraint("booking_itinerary_costs_quantity_check", "\"Quantity\" > 0");
                t.HasCheckConstraint(
                    "booking_itinerary_costs_free_amount_check",
                    "(\"BillingUnit\" = 'FREE' AND \"UnitPrice\" IS NULL AND \"CurrencyId\" IS NULL) "
                        + "OR (\"BillingUnit\" != 'FREE' AND \"UnitPrice\" IS NOT NULL AND \"CurrencyId\" IS NOT NULL)"
                );
            }
        );

        builder
            .HasOne(x => x.BookingItinerary)
            .WithMany()
            .HasForeignKey(x => x.BookingItineraryId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("booking_itinerary_costs_itinerary_fkey");

        // Restrict, no Cascade como la plantilla: un servicio cotizado en una venta no se borra
        // en silencio con el catálogo.
        builder
            .HasOne(x => x.Service)
            .WithMany()
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("booking_itinerary_costs_service_fkey");

        builder
            .HasOne(x => x.Supplier)
            .WithMany()
            .HasForeignKey(x => x.SupplierId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("booking_itinerary_costs_supplier_fkey");

        builder
            .HasOne(x => x.Currency)
            .WithMany()
            .HasForeignKey(x => x.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("booking_itinerary_costs_currency_fkey");

        builder.Property(x => x.BillingUnit).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(12, 2);
        builder.Property(x => x.UnitPrice).HasPrecision(12, 2);
        builder.Ignore(x => x.LineTotal);

        builder.HasIndex(x => x.BookingItineraryId);
        builder.HasIndex(x => x.ServiceId);
        builder.HasIndex(x => x.SupplierId);
        builder.HasIndex(x => x.CurrencyId);
    }
}
