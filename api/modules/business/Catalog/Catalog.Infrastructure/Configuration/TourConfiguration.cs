using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Persistence;

namespace Catalog.Infrastructure.Configuration;

public sealed class TourConfiguration : BaseEntityConfiguration<Tour>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Tour> builder)
    {
        // Sin HasQueryFilter: el soft-delete se filtra explícito en el molde de lectura.
        // Ojo con el casing: las columnas reales son PascalCase ("Days"), no snake_case. El
        // repo no usa convención snake_case pese a lo que muestra database/schema.sql.
        builder.ToTable(
            "tours",
            "catalog",
            t =>
            {
                t.HasCheckConstraint("tours_days_check", "\"Days\" > 0");
                t.HasCheckConstraint("tours_nights_check", "\"Nights\" >= 0");
            }
        );

        builder.Property(x => x.Days).IsRequired();
        builder.Property(x => x.Nights).IsRequired();
    }
}
