using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Configuration;

/// <summary>
/// IEntityTypeConfiguration directo y no BaseEntityConfiguration: esa abre con HasKey(e => e.Id)
/// y este vínculo no tiene Id. Mismo criterio que AccountRoleConfiguration.
/// </summary>
public sealed class TourDestinationLinkConfiguration : IEntityTypeConfiguration<TourDestinationLink>
{
    public void Configure(EntityTypeBuilder<TourDestinationLink> builder)
    {
        builder.ToTable("tour_destination_links", "catalog");

        builder.HasKey(x => new { x.TourId, x.DestinationId });

        builder
            .HasOne<Tour>()
            .WithMany()
            .HasForeignKey(x => x.TourId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("tour_destination_links_tour_fkey");

        // Restrict, igual que en tour_services y por la misma razón.
        builder
            .HasOne<Destination>()
            .WithMany()
            .HasForeignKey(x => x.DestinationId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("tour_destination_links_destination_fkey");
    }
}
