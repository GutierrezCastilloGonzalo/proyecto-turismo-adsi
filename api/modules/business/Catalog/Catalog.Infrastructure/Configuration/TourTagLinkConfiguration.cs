using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Configuration;

/// <summary>
/// IEntityTypeConfiguration directo y no BaseEntityConfiguration: esa abre con HasKey(e => e.Id)
/// y este vínculo no tiene Id. Mismo criterio que AccountRoleConfiguration.
/// </summary>
public sealed class TourTagLinkConfiguration : IEntityTypeConfiguration<TourTagLink>
{
    public void Configure(EntityTypeBuilder<TourTagLink> builder)
    {
        builder.ToTable("tour_tag_links", "catalog");

        builder.HasKey(x => new { x.TourId, x.TagId });

        builder
            .HasOne<Tour>()
            .WithMany()
            .HasForeignKey(x => x.TourId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("tour_tag_links_tour_fkey");

        // Restrict, igual que en tour_services y por la misma razón.
        builder
            .HasOne<Tag>()
            .WithMany()
            .HasForeignKey(x => x.TagId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("tour_tag_links_tag_fkey");
    }
}
