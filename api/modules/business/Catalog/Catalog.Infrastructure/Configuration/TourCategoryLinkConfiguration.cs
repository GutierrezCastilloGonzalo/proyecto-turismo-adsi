using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Configuration;

/// <summary>
/// IEntityTypeConfiguration directo y no BaseEntityConfiguration: esa abre con HasKey(e => e.Id)
/// y este vínculo no tiene Id. Mismo criterio que AccountRoleConfiguration.
/// </summary>
public sealed class TourCategoryLinkConfiguration : IEntityTypeConfiguration<TourCategoryLink>
{
    public void Configure(EntityTypeBuilder<TourCategoryLink> builder)
    {
        builder.ToTable("tour_category_links", "catalog");

        builder.HasKey(x => new { x.TourId, x.TourCategoryId });

        builder
            .HasOne<Tour>()
            .WithMany()
            .HasForeignKey(x => x.TourId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("tour_category_links_tour_fkey");

        // Restrict, igual que en tour_services y por la misma razón.
        builder
            .HasOne<TourCategory>()
            .WithMany()
            .HasForeignKey(x => x.TourCategoryId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("tour_category_links_tour_category_fkey");
    }
}
