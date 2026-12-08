using IdentityLookup.Domain.Entities;
using IdentityLookup.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IdentityLookup.Infrastructure.Configuration;

public class LegalEstablishmentCacheConfiguration
    : IdentityLookupEntityConfiguration<LegalEstablishmentCache>
{
    protected override void ConfigureEntity(EntityTypeBuilder<LegalEstablishmentCache> entity)
    {
        entity.ToTable("legal_establishment_cache", "identity_lookup");

        entity.Property(e => e.SunatCode).HasMaxLength(10);
        entity.Property(e => e.Category).HasConversion<string>().HasMaxLength(30);
        entity.Property(e => e.EstablishmentType).HasConversion<string>().HasMaxLength(30);
        entity.Property(e => e.EstablishmentTypeRaw).HasMaxLength(200);
        entity.Property(e => e.Address).HasMaxLength(500);
        entity.Property(e => e.FullAddress).HasMaxLength(500);
        entity.Property(e => e.Department).HasMaxLength(100);
        entity.Property(e => e.Province).HasMaxLength(100);
        entity.Property(e => e.District).HasMaxLength(100);
        entity.Property(e => e.UbigeoSunat).HasMaxLength(10);
        entity.Property(e => e.EconomicActivity).HasMaxLength(300);

        entity.HasIndex(e => e.SunatContributorCacheId);
        entity.HasIndex(e => new { e.SunatContributorCacheId, e.SunatCode }).IsUnique();
    }
}
