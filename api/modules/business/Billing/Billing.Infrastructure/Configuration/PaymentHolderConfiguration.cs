using Billing.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Persistence;

namespace Billing.Infrastructure.Configuration;

public sealed class PaymentHolderConfiguration : BaseEntityConfiguration<PaymentHolder>
{
    protected override void ConfigureEntity(EntityTypeBuilder<PaymentHolder> builder)
    {
        builder.ToTable(
            "payment_holders",
            "billing",
            t =>
                t.HasCheckConstraint(
                    "payment_holders_assigned_amount_check",
                    "\"AssignedAmount\" > 0"
                )
        );

        builder
            .HasOne(x => x.Booking)
            .WithMany()
            .HasForeignKey(x => x.BookingId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("payment_holders_booking_fkey");

        builder
            .Property(x => x.FullName)
            .HasMaxLength(PaymentHolder.FullNameMaxLength)
            .IsRequired();
        builder.Property(x => x.AssignedAmount).HasPrecision(12, 2).IsRequired();

        builder.HasIndex(x => x.BookingId);
    }
}
