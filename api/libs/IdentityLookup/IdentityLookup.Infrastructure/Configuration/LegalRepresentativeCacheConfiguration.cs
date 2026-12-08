using IdentityLookup.Domain.Entities;
using IdentityLookup.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IdentityLookup.Infrastructure.Configuration;

public class LegalRepresentativeCacheConfiguration
    : IdentityLookupEntityConfiguration<LegalRepresentativeCache>
{
    protected override void ConfigureEntity(EntityTypeBuilder<LegalRepresentativeCache> entity)
    {
        entity.ToTable("legal_representative_cache", "identity_lookup");

        entity.Property(e => e.DocumentType).HasMaxLength(50);
        entity.Property(e => e.DocumentNumber).HasMaxLength(20);
        entity.Property(e => e.Name).HasMaxLength(300);
        entity.Property(e => e.Position).HasMaxLength(200);
        entity.Property(e => e.DateFrom).HasMaxLength(20);

        entity.HasIndex(e => e.SunatContributorCacheId);
        entity.HasIndex(e => e.DocumentNumber);
    }
}
