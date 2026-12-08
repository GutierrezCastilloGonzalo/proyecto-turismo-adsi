using I18n.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Setup.Infrastructure.Persistence;

namespace I18n.Infrastructure.Configuration;

public class EntityTranslationConfiguration : BaseEntityConfiguration<EntityTranslation>
{
    protected override void ConfigureEntity(EntityTypeBuilder<EntityTranslation> entity)
    {
        entity.ToTable("entity_translations", "i18n");

        entity.Property(e => e.EntityType).HasMaxLength(64).IsRequired();
        // varchar(5) para espejar catalog.languages.code. Si una crece, la otra también.
        entity.Property(e => e.Locale).HasMaxLength(5).IsRequired();
        entity.Property(e => e.Field).HasMaxLength(64).IsRequired();
        entity.Property(e => e.Value).HasMaxLength(10000).IsRequired();

        entity
            .HasIndex(e => new
            {
                e.EntityType,
                e.EntityId,
                e.Locale,
                e.Field,
            })
            .IsUnique();
    }
}
