using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Persistence;

namespace Catalog.Infrastructure.Configuration;

public sealed class TagConfiguration : BaseEntityConfiguration<Tag>
{
    protected override void ConfigureEntity(EntityTypeBuilder<Tag> builder)
    {
        // Sin HasQueryFilter: el soft-delete se filtra explícito en el molde de lectura.
        // Sin columnas propias: el nombre vive en i18n.entity_translations.
        builder.ToTable("tags", "catalog");
    }
}
