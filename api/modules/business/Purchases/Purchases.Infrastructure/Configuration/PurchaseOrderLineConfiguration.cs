using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Purchases.Domain.Entities;
using Sales.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Purchases.Infrastructure.Configuration;

public sealed class PurchaseOrderLineConfiguration : BaseEntityConfiguration<PurchaseOrderLine>
{
    protected override void ConfigureEntity(EntityTypeBuilder<PurchaseOrderLine> builder)
    {
        builder.ToTable(
            "purchase_order_lines",
            "purchases",
            t =>
            {
                t.HasCheckConstraint(
                    "purchase_order_lines_billing_unit_check",
                    "\"BillingUnit\" IN ('PER_PERSON', 'PER_LOT', 'PER_ROOM_NIGHT', 'PER_NIGHT_FLAT', 'PER_VEHICLE_TRIP')"
                );
                t.HasCheckConstraint("purchase_order_lines_quantity_check", "\"Quantity\" > 0");
                t.HasCheckConstraint("purchase_order_lines_unit_price_check", "\"UnitPrice\" >= 0");
                t.HasCheckConstraint("purchase_order_lines_day_check", "\"DayNumber\" > 0");
            }
        );

        // Restrict: un costo de la venta con una orden viva no se puede borrar (quitar la línea,
        // el día o "volver a la plantilla"). Postgres responde 23503 y el
        // ForeignKeyDeleteConstraintMap lo traduce a 422 (GlobalExceptionHandler). Sin navegación: Sales no conoce Purchases.
        builder
            .HasOne<BookingItineraryCost>()
            .WithMany()
            .HasForeignKey(x => x.BookingItineraryCostId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("purchase_order_lines_cost_fkey");

        builder
            .HasOne<Service>()
            .WithMany()
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("purchase_order_lines_service_fkey");

        builder
            .Property(x => x.ServiceName)
            .HasMaxLength(PurchaseOrderLine.ServiceNameMaxLength)
            .IsRequired();
        builder.Property(x => x.BillingUnit).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(12, 2).IsRequired();
        builder.Property(x => x.UnitPrice).HasPrecision(12, 2).IsRequired();
        builder.Ignore(x => x.LineTotal);

        builder.HasIndex(x => x.PurchaseOrderId);
        builder.HasIndex(x => x.ServiceId);

        // Un costo está a lo sumo en UNA orden viva: al anular, la línea suelta el costo (null)
        // y deja de contar para este índice.
        builder
            .HasIndex(x => x.BookingItineraryCostId)
            .IsUnique()
            .HasFilter("\"BookingItineraryCostId\" IS NOT NULL")
            .HasDatabaseName("purchase_order_lines_cost_live_uidx");
    }
}
