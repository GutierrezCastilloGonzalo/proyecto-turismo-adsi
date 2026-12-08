using System.Text.Json;
using IdentityLookup.Domain.Entities;
using IdentityLookup.Domain.ValueObjects;
using IdentityLookup.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace IdentityLookup.Infrastructure.Configuration;

public class SunatContributorCacheConfiguration
    : IdentityLookupEntityConfiguration<SunatContributorCache>
{
    private static readonly JsonSerializerOptions JsonOpts = new();

    protected override void ConfigureEntity(EntityTypeBuilder<SunatContributorCache> entity)
    {
        entity.ToTable("sunat_contributor_cache", "identity_lookup");

        entity.Property(e => e.Ruc).IsRequired().HasMaxLength(11);
        entity.Property(e => e.BusinessName).HasMaxLength(300);
        entity.Property(e => e.TradeName).HasMaxLength(300);

        entity.Property(e => e.ContributorType).HasConversion<string>().HasMaxLength(60);
        entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(30);
        entity.Property(e => e.Condition).HasConversion<string>().HasMaxLength(30);
        entity.Property(e => e.CpeEmissionSystem).HasConversion<string>().HasMaxLength(30);
        entity.Property(e => e.AccountingSystem).HasConversion<string>().HasMaxLength(30);

        entity.Property(e => e.Address).HasMaxLength(500);
        entity.Property(e => e.FullAddress).HasMaxLength(500);
        entity.Property(e => e.Department).HasMaxLength(100);
        entity.Property(e => e.Province).HasMaxLength(100);
        entity.Property(e => e.District).HasMaxLength(100);
        entity.Property(e => e.UbigeoSunat).HasMaxLength(10);

        entity.Property(e => e.RegistrationDate);
        entity.Property(e => e.ActivityStartDate);
        entity.Property(e => e.ElectronicEmitterSince);
        entity.Property(e => e.PleAffiliatedSince);

        // ── jsonb columns ──
        entity
            .Property(e => e.EconomicActivities)
            .HasColumnType("jsonb")
            .HasConversion(JsonListConverter<EconomicActivity>())
            .Metadata.SetValueComparer(JsonListComparer<EconomicActivity>());

        entity
            .Property(e => e.AuthorizedPrintedReceipts)
            .HasColumnType("jsonb")
            .HasConversion(JsonListConverter<string>())
            .Metadata.SetValueComparer(JsonListComparer<string>());

        entity
            .Property(e => e.ElectronicEmissionSystems)
            .HasColumnType("jsonb")
            .HasConversion(JsonListConverter<ElectronicEmissionInfo>())
            .Metadata.SetValueComparer(JsonListComparer<ElectronicEmissionInfo>());

        entity
            .Property(e => e.ElectronicReceipts)
            .HasColumnType("jsonb")
            .HasConversion(JsonListConverter<ElectronicReceiptInfo>())
            .Metadata.SetValueComparer(JsonListComparer<ElectronicReceiptInfo>());

        entity
            .Property(e => e.SunatPadrones)
            .HasColumnType("jsonb")
            .HasConversion(JsonListConverter<string>())
            .Metadata.SetValueComparer(JsonListComparer<string>());

        entity.Property(e => e.IsWithholdingAgent).HasMaxLength(10);
        entity.Property(e => e.IsPerceptionAgent).HasMaxLength(10);
        entity.Property(e => e.IsFuelPerceptionAgent).HasMaxLength(10);
        entity.Property(e => e.IsGoodTaxpayer).HasMaxLength(10);

        entity.Property(e => e.LastSunatSyncAt);

        entity.HasIndex(e => e.Ruc).IsUnique();
        entity.HasIndex(e => e.BusinessName);

        entity
            .HasMany(e => e.LegalRepresentatives)
            .WithOne(r => r.SunatContributorCache)
            .HasForeignKey(r => r.SunatContributorCacheId)
            .OnDelete(DeleteBehavior.Cascade);

        entity
            .HasMany(e => e.LegalEstablishments)
            .WithOne(r => r.SunatContributorCache)
            .HasForeignKey(r => r.SunatContributorCacheId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static ValueConverter<List<T>, string> JsonListConverter<T>() =>
        new(
            v => JsonSerializer.Serialize(v, JsonOpts),
            v => JsonSerializer.Deserialize<List<T>>(v, JsonOpts) ?? new List<T>()
        );

    private static ValueComparer<List<T>> JsonListComparer<T>() =>
        new(
            (a, b) =>
                JsonSerializer.Serialize(a, JsonOpts) == JsonSerializer.Serialize(b, JsonOpts),
            v => v == null ? 0 : JsonSerializer.Serialize(v, JsonOpts).GetHashCode(),
            v =>
                JsonSerializer.Deserialize<List<T>>(JsonSerializer.Serialize(v, JsonOpts), JsonOpts)
                ?? new List<T>()
        );
}
