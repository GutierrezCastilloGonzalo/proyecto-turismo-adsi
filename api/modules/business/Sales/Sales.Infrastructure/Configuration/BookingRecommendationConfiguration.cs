using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sales.Domain.Entities;
using Setup.Infrastructure.Persistence;

namespace Sales.Infrastructure.Configuration;

public sealed class BookingRecommendationConfiguration
    : BaseEntityConfiguration<BookingRecommendation>
{
    protected override void ConfigureEntity(EntityTypeBuilder<BookingRecommendation> builder)
    {
        builder.ToTable(
            "booking_recommendations",
            "sales",
            t =>
                t.HasCheckConstraint(
                    "booking_recommendations_sort_order_check",
                    "\"SortOrder\" >= 0"
                )
        );

        builder
            .HasOne(x => x.Booking)
            .WithMany()
            .HasForeignKey(x => x.BookingId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("booking_recommendations_booking_fkey");

        builder
            .HasOne(x => x.BookingItem)
            .WithMany()
            .HasForeignKey(x => x.BookingItemId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("booking_recommendations_item_fkey");

        builder
            .Property(x => x.RecommendationText)
            .HasMaxLength(BookingRecommendation.RecommendationTextMaxLength)
            .IsRequired();
        builder.Property(x => x.SortOrder).IsRequired().HasDefaultValue(0);
        builder.Property(x => x.IsEdited).IsRequired().HasDefaultValue(false);

        builder.HasIndex(x => x.BookingId);
        builder.HasIndex(x => x.BookingItemId);
    }
}
