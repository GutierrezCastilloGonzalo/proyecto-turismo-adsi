using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Configuration;

/// <summary>
/// IEntityTypeConfiguration directo y no BaseEntityConfiguration: esa abre con HasKey(e => e.Id)
/// y este vínculo no tiene Id. Mismo criterio que AccountRoleConfiguration.
/// </summary>
public sealed class TourRecommendationConfiguration : IEntityTypeConfiguration<TourRecommendation>
{
    public void Configure(EntityTypeBuilder<TourRecommendation> builder)
    {
        builder.ToTable("tour_recommendations", "catalog");

        builder.HasKey(x => new { x.TourId, x.RecommendationId });

        builder
            .HasOne<Tour>()
            .WithMany()
            .HasForeignKey(x => x.TourId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("tour_recommendations_tour_fkey");

        // Restrict, igual que en tour_services y por la misma razón.
        builder
            .HasOne<Recommendation>()
            .WithMany()
            .HasForeignKey(x => x.RecommendationId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("tour_recommendations_recommendation_fkey");
    }
}
