using Billing.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Setup.Infrastructure.Persistence;
using Storage.Domain.ValueObjects;
using Jsonb = Setup.Infrastructure.Configuration.Jsonb;

namespace Billing.Infrastructure.Configuration;

public sealed class PaymentConfiguration : BaseEntityConfiguration<Payment>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable(
            "payments",
            "billing",
            t =>
            {
                t.HasCheckConstraint("payments_amount_check", "\"Amount\" > 0");
                t.HasCheckConstraint("payments_exchange_rate_check", "\"ExchangeRate\" > 0");
                // Una fila no puede ser devolución de sí misma.
                t.HasCheckConstraint(
                    "payments_reverses_self_check",
                    "\"ReversesPaymentId\" IS NULL OR \"ReversesPaymentId\" <> \"Id\""
                );
            }
        );

        builder
            .HasOne(x => x.PaymentHolder)
            .WithMany()
            .HasForeignKey(x => x.PaymentHolderId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("payments_payment_holder_fkey");

        // Restrict y no Cascade: borrar un abono que ya tiene devolución dejaría el movimiento en
        // contra sin explicación. El original se archiva, no se borra.
        builder
            .HasOne(x => x.ReversedPayment)
            .WithMany()
            .HasForeignKey(x => x.ReversesPaymentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("payments_reverses_payment_fkey");

        builder.Property(x => x.Amount).HasPrecision(12, 2).IsRequired();
        builder.Property(x => x.ConvertedAmount).HasPrecision(12, 2).IsRequired();
        builder.Property(x => x.ExchangeRate).HasPrecision(18, 6).IsRequired();

        builder
            .Property(x => x.Currency)
            .HasMaxLength(Payment.CurrencyLength)
            .IsFixedLength()
            .IsRequired();

        builder.Property(x => x.Reference).HasMaxLength(Payment.ReferenceMaxLength);

        // El StoredFile entra como jsonb dentro de la fila, igual que en tour_images. El comparer
        // es obligatorio: sin él EF compara la referencia y no detecta cambios dentro del VO.
        //
        // El converter de Jsonb es no-nullable y la columna sí lo es; el cast es seguro porque EF
        // no invoca el converter cuando el valor es null, lo guarda como NULL directamente.
        builder
            .Property(x => x.Receipt)
            .HasConversion(
                (ValueConverter<StoredFile?, string>)(object)Jsonb.Conv<StoredFile>(),
                Jsonb.Cmp<StoredFile>()
            )
            .HasColumnType("jsonb");

        // Enums como texto: estos valores salen en reportes contables y un int suelto no dice nada.
        builder.Property(x => x.Method).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();

        builder.HasIndex(x => x.PaymentHolderId);
        builder.HasIndex(x => x.PaymentDate);
        builder.HasIndex(x => x.ReversesPaymentId);
    }
}
