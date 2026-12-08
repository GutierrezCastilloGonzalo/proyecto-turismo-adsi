using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Configuration;
using Storage.Domain.ValueObjects;

namespace Catalog.Infrastructure.Configuration;

public sealed class TourImageConfiguration : BaseEntityConfiguration<TourImage>
{
    protected override void ConfigureEntity(EntityTypeBuilder<TourImage> builder)
    {
        // Ojo con el casing: las columnas reales son PascalCase ("SortOrder"), no snake_case. El
        // repo no usa convención snake_case pese a lo que muestra database/schema.sql.
        builder.ToTable(
            "tour_images",
            "catalog",
            t => t.HasCheckConstraint("tour_images_sort_order_check", "\"SortOrder\" >= 0")
        );

        builder.Property(x => x.TourId).IsRequired();
        builder.Property(x => x.ItineraryId).IsRequired(false);
        builder.Property(x => x.IsCover).IsRequired();
        builder.Property(x => x.SortOrder).IsRequired();

        // El StoredFile entra como jsonb dentro de la fila. El comparer es obligatorio: sin él EF
        // compara la referencia y no detecta cambios dentro del VO.
        builder
            .Property(x => x.File)
            .HasConversion(Jsonb.Conv<StoredFile>(), Jsonb.Cmp<StoredFile>())
            .HasColumnType("jsonb")
            .IsRequired();

        // Cascade: las imágenes no existen sin su tour. DeleteTour limpia el texto i18n antes de
        // borrar, porque i18n.entity_translations es polimórfica y la cascada no la alcanza.
        builder
            .HasOne(x => x.Tour)
            .WithMany()
            .HasForeignKey(x => x.TourId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("tour_images_tour_fkey");

        // Relación opcional con un día de itinerario. Si se elimina el itinerario, la foto pasa a ser general.
        builder
            .HasOne(x => x.Itinerary)
            .WithMany()
            .HasForeignKey(x => x.ItineraryId)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("tour_images_itinerary_fkey");

        builder.HasIndex(x => x.ItineraryId);

        // Una portada por tour, a lo sumo. Un tour puede no tener ninguna: por eso el índice es
        // parcial y no un UNIQUE plano.
        builder.HasIndex(x => x.TourId).IsUnique().HasFilter("\"IsCover\" = TRUE");

        // Índice de apoyo del orden. NO único a propósito: hacerlo único obligaría a un flush
        // intermedio en cada reordenamiento, y el desempate por CreatedAt ya da un orden estable.
        builder.HasIndex(x => new { x.TourId, x.SortOrder });
    }
}
