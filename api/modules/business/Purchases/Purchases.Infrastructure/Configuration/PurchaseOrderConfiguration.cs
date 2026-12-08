using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Purchases.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Purchases.Infrastructure.Configuration;

public sealed class PurchaseOrderConfiguration : BaseEntityConfiguration<PurchaseOrder>
{
    protected override void ConfigureEntity(EntityTypeBuilder<PurchaseOrder> builder)
    {
        builder.ToTable(
            "purchase_orders",
            "purchases",
            t =>
            {
                t.HasCheckConstraint(
                    "purchase_orders_status_check",
                    "\"Status\" IN ('DRAFT', 'SENT', 'CONFIRMED', 'CANCELLED')"
                );
                t.HasCheckConstraint("purchase_orders_total_check", "\"TotalAmount\" >= 0");
            }
        );

        // Restrict en las tres: una reserva, un proveedor o una moneda con compras encima no se
        // borran en silencio.
        builder
            .HasOne(x => x.Booking)
            .WithMany()
            .HasForeignKey(x => x.BookingId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("purchase_orders_booking_fkey");

        builder
            .HasOne(x => x.Supplier)
            .WithMany()
            .HasForeignKey(x => x.SupplierId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("purchase_orders_supplier_fkey");

        builder
            .HasOne(x => x.Currency)
            .WithMany()
            .HasForeignKey(x => x.CurrencyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("purchase_orders_currency_fkey");

        builder
            .HasMany(x => x.Lines)
            .WithOne()
            .HasForeignKey(x => x.PurchaseOrderId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("purchase_order_lines_order_fkey");

        builder
            .Navigation(x => x.Lines)
            .HasField("_lines")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Property(x => x.Code).HasMaxLength(PurchaseOrder.CodeMaxLength).IsRequired();
        builder.Property(x => x.Status).HasMaxLength(20).IsRequired();
        builder
            .Property(x => x.ConfirmationCode)
            .HasMaxLength(PurchaseOrder.ConfirmationCodeMaxLength);
        builder.Property(x => x.Notes).HasMaxLength(PurchaseOrder.NotesMaxLength);
        builder
            .Property(x => x.CancellationReason)
            .HasMaxLength(PurchaseOrder.CancellationReasonMaxLength);
        builder.Property(x => x.TotalAmount).HasPrecision(12, 2).IsRequired();

        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => x.BookingId);
        builder.HasIndex(x => x.SupplierId);
        builder.HasIndex(x => x.CurrencyId);
        builder.HasIndex(x => x.Status);
    }
}
