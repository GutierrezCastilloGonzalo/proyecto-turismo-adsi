using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Persistence;

namespace Catalog.Infrastructure.Configuration;

public sealed class LanguageConfiguration : BaseEntityConfiguration<Language>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Language> builder)
    {
        builder.ToTable("languages", "catalog");

        builder.Property(x => x.Code).HasMaxLength(5).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(50).IsRequired();
        builder.Property(x => x.IsDefault).IsRequired();

        // Sin filtro por IsActive, a diferencia de CurrencyConfiguration: bookings.language_id
        // es un snapshot con ON DELETE RESTRICT y customers.language_id una preferencia
        // guardada. Dos filas con el mismo código — una archivada, una viva — harían que esos
        // FKs dejaran de identificar un idioma sin ambigüedad. Se reactiva, no se recrea.
        builder.HasIndex(x => x.Code).IsUnique();

        // Exactamente un idioma por defecto en toda la tabla.
        builder.HasIndex(x => x.IsDefault).IsUnique().HasFilter("\"IsDefault\" = TRUE");
    }
}
