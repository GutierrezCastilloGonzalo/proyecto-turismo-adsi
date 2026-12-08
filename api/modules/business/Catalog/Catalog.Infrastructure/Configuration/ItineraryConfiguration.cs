using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Persistence;

namespace Catalog.Infrastructure.Configuration;

public sealed class ItineraryConfiguration : BaseEntityConfiguration<Itinerary>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Itinerary> builder)
    {
        // Ojo con el casing: las columnas reales son PascalCase ("DayNumber"), no snake_case. El
        // repo no usa convención snake_case pese a lo que muestra database/schema.sql.
        builder.ToTable(
            "itineraries",
            "catalog",
            t => t.HasCheckConstraint("itineraries_day_number_check", "\"DayNumber\" > 0")
        );

        builder.Property(x => x.TourId).IsRequired();
        builder.Property(x => x.DayNumber).IsRequired();

        // Cascade: los días no existen sin su tour. DeleteTour limpia el texto i18n antes de
        // borrar, porque i18n.entity_translations es polimórfica y la cascada no la alcanza.
        builder
            .HasOne(x => x.Tour)
            .WithMany()
            .HasForeignKey(x => x.TourId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("itineraries_tour_fkey");

        // Índice plano, sin filtro parcial por IsActive: no hay archivado que libere números.
        builder.HasIndex(x => new { x.TourId, x.DayNumber }).IsUnique();
    }
}
