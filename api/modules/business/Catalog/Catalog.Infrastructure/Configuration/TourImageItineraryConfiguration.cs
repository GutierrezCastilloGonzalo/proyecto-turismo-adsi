using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Configuration;

public sealed class TourImageItineraryConfiguration : IEntityTypeConfiguration<TourImageItinerary>
{
    public void Configure(EntityTypeBuilder<TourImageItinerary> builder)
    {
        builder.ToTable("tour_image_itineraries", "catalog");

        builder.HasKey(x => new { x.TourImageId, x.ItineraryId });

        builder
            .HasOne(x => x.TourImage)
            .WithMany(x => x.Itineraries)
            .HasForeignKey(x => x.TourImageId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("tour_image_itineraries_image_fkey");

        builder
            .HasOne(x => x.Itinerary)
            .WithMany()
            .HasForeignKey(x => x.ItineraryId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("tour_image_itineraries_itinerary_fkey");

        builder.HasIndex(x => x.ItineraryId);
    }
}
