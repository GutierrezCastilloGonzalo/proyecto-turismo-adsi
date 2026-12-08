using IdentityLookup.Domain.Entities;
using IdentityLookup.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IdentityLookup.Infrastructure.Configuration;

public class NaturalPersonCacheConfiguration : IdentityLookupEntityConfiguration<NaturalPersonCache>
{
    protected override void ConfigureEntity(EntityTypeBuilder<NaturalPersonCache> entity)
    {
        entity.ToTable("natural_person_cache", "identity_lookup");

        entity.Property(e => e.Dni).IsRequired().HasMaxLength(8);
        entity.Property(e => e.Names).HasMaxLength(150);
        entity.Property(e => e.PaternalSurname).HasMaxLength(150);
        entity.Property(e => e.MaternalSurname).HasMaxLength(150);
        entity.Property(e => e.Name).IsRequired().HasMaxLength(300);

        entity.HasIndex(e => e.Dni).IsUnique();
        entity.HasIndex(e => e.Name);
    }
}
