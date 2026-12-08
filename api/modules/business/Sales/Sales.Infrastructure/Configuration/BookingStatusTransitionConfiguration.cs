using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sales.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Sales.Infrastructure.Configuration;

public sealed class BookingStatusTransitionConfiguration
    : BaseEntityConfiguration<BookingStatusTransition>
{
    protected override void ConfigureEntity(EntityTypeBuilder<BookingStatusTransition> builder)
    {
        builder.ToTable("booking_status_transitions", "sales");

        builder
            .HasOne(x => x.Booking)
            .WithMany()
            .HasForeignKey(x => x.BookingId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("booking_status_transitions_booking_fkey");

        builder
            .HasOne(x => x.Reason)
            .WithMany()
            .HasForeignKey(x => x.ReasonId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("booking_status_transitions_reason_fkey");

        builder.Property(x => x.FromStatus).HasMaxLength(20).IsRequired();
        builder.Property(x => x.ToStatus).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Detail).HasMaxLength(BookingStatusTransition.DetailMaxLength);

        builder.HasIndex(x => x.BookingId);
    }
}
