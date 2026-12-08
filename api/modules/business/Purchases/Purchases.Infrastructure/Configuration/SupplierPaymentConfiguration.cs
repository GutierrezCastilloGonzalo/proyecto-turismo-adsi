using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Purchases.Domain.Entities;
using Setup.Infrastructure.Persistence;
using Storage.Domain.ValueObjects;
using Jsonb = Setup.Infrastructure.Configuration.Jsonb;

namespace Purchases.Infrastructure.Configuration;

public sealed class SupplierPaymentConfiguration : BaseEntityConfiguration<SupplierPayment>
{
    protected override void ConfigureEntity(EntityTypeBuilder<SupplierPayment> builder)
    {
        builder.ToTable(
            "supplier_payments",
            "purchases",
            t => t.HasCheckConstraint("supplier_payments_amount_check", "\"Amount\" > 0")
        );

        // Restrict y no Cascade: una orden con pagos registrados no desaparece con su rastro.
        builder
            .HasOne(x => x.PurchaseOrder)
            .WithMany()
            .HasForeignKey(x => x.PurchaseOrderId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("supplier_payments_order_fkey");

        builder.Property(x => x.Amount).HasPrecision(12, 2).IsRequired();
        builder.Property(x => x.Reference).HasMaxLength(SupplierPayment.ReferenceMaxLength);
        builder.Property(x => x.VoidReason).HasMaxLength(SupplierPayment.VoidReasonMaxLength);
        builder.Property(x => x.Method).HasConversion<string>().HasMaxLength(30).IsRequired();

        // Mismo mapeo que billing.payments.Receipt: jsonb con comparer para detectar cambios
        // dentro del VO; el cast es seguro porque EF no invoca el converter con null.
        builder
            .Property(x => x.Receipt)
            .HasConversion(
                (ValueConverter<StoredFile?, string>)(object)Jsonb.Conv<StoredFile>(),
                Jsonb.Cmp<StoredFile>()
            )
            .HasColumnType("jsonb");

        builder.HasIndex(x => x.PurchaseOrderId);
        builder.HasIndex(x => x.PaymentDate);
    }
}
