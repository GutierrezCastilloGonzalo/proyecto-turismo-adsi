using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Configuration;

/// <summary>
/// IEntityTypeConfiguration directo y no BaseEntityConfiguration: esa abre con HasKey(e => e.Id)
/// y este vínculo no tiene Id. Mismo criterio que AccountRoleConfiguration.
/// </summary>
public sealed class TourServiceConfiguration : IEntityTypeConfiguration<TourService>
{
    public void Configure(EntityTypeBuilder<TourService> builder)
    {
        builder.ToTable("tour_services", "catalog");

        builder.HasKey(x => new { x.TourId, x.ServiceId });

        builder.Property(x => x.IsIncluded).IsRequired();
        builder.Property(x => x.SortOrder).IsRequired();
        builder.Property(x => x.IsOptional).IsRequired();

        // Cascade: el vínculo no existe sin el tour, y no tiene texto i18n propio que limpiar.
        builder
            .HasOne<Tour>()
            .WithMany()
            .HasForeignKey(x => x.TourId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("tour_services_tour_fkey");

        // Restrict y no Cascade pese a lo que dice database/schema.sql: la lista de inclusiones es
        // contenido que ve el cliente, y ordenar el catálogo no debe mutarla en silencio. Para
        // retirar un servicio está Deactivate.
        builder
            .HasOne<Service>()
            .WithMany()
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("tour_services_service_fkey");
    }
}
