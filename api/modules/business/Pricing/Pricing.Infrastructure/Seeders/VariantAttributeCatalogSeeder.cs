using System.Security.Cryptography;
using System.Text;
using I18n.Application.Services;
using I18n.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Pricing.Domain.Entities;
using Pricing.Domain.I18n;
using Setup.Application.Seeders;

namespace Pricing.Infrastructure.Seeders;

/// <summary>
/// Vocabulario base con el que varían los tours. No es data de demo: cualquier agencia peruana
/// cotiza por estos cuatro ejes, así que corre en todos los ambientes. Solo siembra el catálogo
/// global — qué ejes usa cada tour y cuánto suma cada valor lo configura el tarifario.
/// </summary>
public sealed class VariantAttributeCatalogSeeder(
    DbContext db,
    IEntityTranslationSync translationSync,
    ILogger<VariantAttributeCatalogSeeder> logger
) : IStartupSeeder
{
    private sealed record AttributeSeed(
        string Code,
        string Name,
        string NameEn,
        (string Code, string Name, string NameEn)[] Values
    );

    private static readonly AttributeSeed[] Catalog =
    [
        new(
            "SERVICE_MODALITY",
            "Modalidad de servicio",
            "Service modality",
            [("SHARED", "Compartido", "Shared"), ("PRIVATE", "Privado", "Private")]
        ),
        new(
            "PASSENGER_TYPE",
            "Tipo de pasajero",
            "Passenger type",
            [
                ("ADULT", "Adulto", "Adult"),
                ("STUDENT", "Estudiante", "Student"),
                ("CHILD", "Niño", "Child"),
                ("INFANT", "Infante", "Infant"),
            ]
        ),
        new(
            "NATIONALITY_TYPE",
            "Nacionalidad",
            "Nationality",
            [
                ("NATIONAL", "Nacional", "National"),
                ("FOREIGN", "Extranjero", "Foreigner"),
                ("COMMUNITY", "Comunidad Andina", "Andean Community"),
            ]
        ),
        new(
            "ROOM_TYPE",
            "Acomodación",
            "Accommodation",
            [
                ("SIMPLE", "Simple", "Single room"),
                ("DOUBLE", "Doble", "Double room"),
                ("TRIPLE", "Triple", "Triple room"),
                ("MATRIMONIAL", "Matrimonial", "Matrimonial room"),
            ]
        ),
    ];

    public string Name => "Pricing.VariantAttributeCatalog";
    public int Order => 25;

    public string ComputeHash()
    {
        var content =
            "v2:with-en-translations:"
            + string.Join(
                ";",
                Catalog.Select(a => $"{a.Code}={string.Join(",", a.Values.Select(v => v.Code))}")
            );
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
    }

    public async Task SeedAsync(CancellationToken ct)
    {
        var inserted = 0;

        foreach (var seed in Catalog)
        {
            var attribute = await db.Set<VariantAttribute>()
                .FirstOrDefaultAsync(x => x.Code == seed.Code, ct);

            if (attribute is null)
            {
                attribute = new VariantAttribute(seed.Code);
                db.Set<VariantAttribute>().Add(attribute);
                await translationSync.UpsertAdminLocaleAsync(
                    PricingEntityTypes.VariantAttribute,
                    attribute.Id,
                    TranslationFieldValues.NameOnly(seed.Name),
                    ct
                );
                inserted++;
            }

            if (!string.IsNullOrWhiteSpace(seed.NameEn))
            {
                await UpsertTranslationAsync(
                    PricingEntityTypes.VariantAttribute,
                    attribute.Id,
                    "en",
                    "name",
                    seed.NameEn,
                    ct
                );
            }

            foreach (var value in seed.Values)
            {
                var entity = await db.Set<VariantAttributeValue>()
                    .FirstOrDefaultAsync(
                        x => x.VariantAttributeId == attribute.Id && x.Code == value.Code,
                        ct
                    );
                if (entity is null)
                {
                    entity = new VariantAttributeValue(attribute.Id, value.Code);
                    db.Set<VariantAttributeValue>().Add(entity);
                    await translationSync.UpsertAdminLocaleAsync(
                        PricingEntityTypes.VariantAttributeValue,
                        entity.Id,
                        TranslationFieldValues.NameOnly(value.Name),
                        ct
                    );
                    inserted++;
                }

                if (!string.IsNullOrWhiteSpace(value.NameEn))
                {
                    await UpsertTranslationAsync(
                        PricingEntityTypes.VariantAttributeValue,
                        entity.Id,
                        "en",
                        "name",
                        value.NameEn,
                        ct
                    );
                }
            }
        }

        await db.SaveChangesAsync(ct);
        if (inserted > 0)
        {
            logger.LogInformation(
                "Seeder {Name} insertó {Count} ejes/valores de variación.",
                Name,
                inserted
            );
        }
    }

    private async Task UpsertTranslationAsync(
        string entityType,
        Guid entityId,
        string locale,
        string field,
        string value,
        CancellationToken ct
    )
    {
        var row = await db.Set<EntityTranslation>()
            .FirstOrDefaultAsync(
                t =>
                    t.EntityType == entityType
                    && t.EntityId == entityId
                    && t.Locale == locale
                    && t.Field == field,
                ct
            );

        if (row is null)
        {
            db.Set<EntityTranslation>()
                .Add(new EntityTranslation(entityType, entityId, locale, field, value));
        }
        else
        {
            row.UpdateValue(value);
        }
    }
}
