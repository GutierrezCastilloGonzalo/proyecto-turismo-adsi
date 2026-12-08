using System.Linq.Expressions;
using Catalog.Application.Itineraries.Commands;
using Catalog.Application.Tours;
using Catalog.Application.Tours.Commands;
using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using Catalog.Infrastructure.Repositories;
using I18n.Application.Services;
using I18n.Domain.Entities;
using I18n.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Pricing.Domain.Entities;
using Pricing.Domain.Enums;
using Pricing.Domain.I18n;
using Pricing.Infrastructure.Repositories;
using Setup.Domain.Entities;
using Storage.Abstractions;
using Storage.Domain;
using Storage.Domain.ValueObjects;
using Suppliers.Domain.Entities;
using Suppliers.Infrastructure.Repositories;
using TourismHub.Infrastructure.Persistence;
using Xunit;

namespace Catalog.IntegrationTests.Tours;

[Collection(nameof(PostgresCollection))]
public sealed class DuplicateTourTests(PostgresFixture fixture)
{
    private static IEntityTranslationSync Sync(ApplicationDbContext db) =>
        new EntityTranslationSync(new EntityTranslationRepository(db));

    private static TourDuplicator BuildDuplicator(
        ApplicationDbContext db,
        IStorageService storage
    ) =>
        new(
            new TourRepository(db),
            new EntityTranslationRepository(db),
            new ItineraryRepository(db),
            new ItineraryCostRepository(db),
            new TourCategoryLinkRepository(db),
            new TourDestinationLinkRepository(db),
            new TourTagLinkRepository(db),
            new TourServiceRepository(db),
            new TourRecommendationRepository(db),
            new TourImageRepository(db),
            storage,
            new TourTariffRepository(db),
            new TourAttributeLineRepository(db),
            new TourAttributeValueRepository(db),
            new TourVariantRepository(db),
            new TourVariantValueRepository(db),
            new VariantPriceTierRepository(db)
        );

    [Fact]
    public async Task Duplicate_copia_detalles_e_itinerario_con_nombre_por_defecto()
    {
        await fixture.ResetToursAsync();

        Guid sourceId;
        await using (var db = fixture.CreateContext())
        {
            var handler = new CreateTourCommandHandler(
                db,
                new CreateTourCommandValidator(),
                new TourRepository(db),
                Sync(db)
            );
            sourceId = (
                await handler.Handle(
                    new CreateTourCommand("Salkantay", "Cinco días", 5, 4),
                    default
                )
            ).Id;
        }

        foreach (
            var (day, title) in new[] { (1, "Cusco – Soraypampa"), (2, "Salkantay – Chaullay") }
        )
        {
            await using var db = fixture.CreateContext();
            var handler = new CreateItineraryCommandHandler(
                db,
                new CreateItineraryCommandValidator(),
                new ItineraryRepository(db),
                new TourRepository(db),
                Sync(db)
            );
            await handler.Handle(
                new CreateItineraryCommand(sourceId, day, title, $"Relato del día {day}."),
                default
            );
        }

        Guid newId;
        await using (var db = fixture.CreateContext())
        {
            var handler = new DuplicateTourCommandHandler(
                db,
                new DuplicateTourCommandValidator(),
                new TourRepository(db),
                BuildDuplicator(db, new TourImages.FakeStorageService())
            );
            var response = await handler.Handle(
                new DuplicateTourCommand(
                    sourceId,
                    null,
                    [DuplicateTourSections.Details, DuplicateTourSections.Itinerary]
                ),
                default
            );
            newId = response.Id;
            Assert.Equal("Salkantay (copia)", response.Name);
            Assert.Equal("Cinco días", response.Description);
        }

        await using var verify = fixture.CreateContext();

        var copy = await verify.Set<Tour>().FirstAsync(t => t.Id == newId);
        Assert.NotEqual(sourceId, copy.Id);
        Assert.Equal(5, copy.Days);
        Assert.Equal(4, copy.Nights);

        var texts = await verify
            .Set<EntityTranslation>()
            .Where(e => e.EntityType == CatalogEntityTypes.Tour && e.EntityId == newId)
            .ToListAsync();
        Assert.Equal(2, texts.Count);
        Assert.Contains(texts, t => t.Field == "name" && t.Value == "Salkantay (copia)");
        Assert.Contains(texts, t => t.Field == "description" && t.Value == "Cinco días");

        var days = await verify
            .Set<Itinerary>()
            .Where(i => i.TourId == newId)
            .OrderBy(i => i.DayNumber)
            .ToListAsync();
        Assert.Equal([1, 2], days.Select(d => d.DayNumber).ToArray());

        var dayTexts = await verify
            .Set<EntityTranslation>()
            .Where(e =>
                e.EntityType == CatalogEntityTypes.Itinerary
                && days.Select(d => d.Id).Contains(e.EntityId)
            )
            .ToListAsync();
        Assert.Equal(4, dayTexts.Count);
        Assert.Contains(dayTexts, t => t.Field == "title" && t.Value == "Cusco – Soraypampa");
    }

    [Fact]
    public async Task Duplicate_respeta_el_nombre_del_solicitante()
    {
        await fixture.ResetToursAsync();

        Guid sourceId;
        await using (var db = fixture.CreateContext())
        {
            var handler = new CreateTourCommandHandler(
                db,
                new CreateTourCommandValidator(),
                new TourRepository(db),
                Sync(db)
            );
            sourceId = (
                await handler.Handle(new CreateTourCommand("Lima", null, 1, 0), default)
            ).Id;
        }

        await using (var db = fixture.CreateContext())
        {
            var handler = new DuplicateTourCommandHandler(
                db,
                new DuplicateTourCommandValidator(),
                new TourRepository(db),
                BuildDuplicator(db, new TourImages.FakeStorageService())
            );
            var response = await handler.Handle(
                new DuplicateTourCommand(sourceId, "Lima exprés", [DuplicateTourSections.Details]),
                default
            );
            Assert.Equal("Lima exprés", response.Name);
        }
    }

    [Fact]
    public async Task Duplicate_copia_todas_las_secciones()
    {
        await fixture.ResetTourLinksAsync();

        Guid sourceId;
        var storage = new DuplicateTourStorageFake();
        storage.Seed("test-images/dup-a.jpg", [1, 2, 3, 4], "image/jpeg");

        await using (var db = fixture.CreateContext())
        {
            var currency = new Currency("DUP", "Duplicado", "D$");
            var service = Service.Create();
            var recommendation = Recommendation.Create();
            var category = TourCategory.Create();
            var destination = Destination.Create();
            var tag = Tag.Create();
            var attribute = new VariantAttribute("DUPNAT");
            var attributeValue = new VariantAttributeValue(attribute.Id, "DUPNAC");
            db.Set<Currency>().Add(currency);
            db.Set<Service>().Add(service);
            db.Set<Recommendation>().Add(recommendation);
            db.Set<TourCategory>().Add(category);
            db.Set<Destination>().Add(destination);
            db.Set<Tag>().Add(tag);
            db.Set<VariantAttribute>().Add(attribute);
            db.Set<VariantAttributeValue>().Add(attributeValue);
            await db.SaveChangesAsync();

            var createTour = new CreateTourCommandHandler(
                db,
                new CreateTourCommandValidator(),
                new TourRepository(db),
                Sync(db)
            );
            sourceId = (
                await createTour.Handle(new CreateTourCommand("Completo", "Todo", 2, 1), default)
            ).Id;

            var createDay = new CreateItineraryCommandHandler(
                db,
                new CreateItineraryCommandValidator(),
                new ItineraryRepository(db),
                new TourRepository(db),
                Sync(db)
            );
            var dayId = (
                await createDay.Handle(
                    new CreateItineraryCommand(sourceId, 1, "Día uno", "Relato uno."),
                    default
                )
            ).Id;

            db.Set<TourCategoryLink>().Add(new TourCategoryLink(sourceId, category.Id));
            db.Set<TourDestinationLink>().Add(new TourDestinationLink(sourceId, destination.Id));
            db.Set<TourTagLink>().Add(new TourTagLink(sourceId, tag.Id));
            db.Set<TourService>().Add(new TourService(sourceId, service.Id, true));
            db.Set<TourRecommendation>().Add(new TourRecommendation(sourceId, recommendation.Id));
            db.Set<ItineraryCost>()
                .Add(
                    new ItineraryCost(
                        dayId,
                        service.Id,
                        null,
                        ItineraryCost.BillingUnits.PerPerson,
                        1m,
                        120m,
                        currency.Id
                    )
                );

            var image = new TourImage(
                sourceId,
                new StoredFile("test-images/dup-a.jpg", "dup-a.jpg", "image/jpeg", 4),
                0
            );
            image.MarkAsCover();
            db.Set<TourImage>().Add(image);
            db.Set<EntityTranslation>()
                .Add(
                    new EntityTranslation(
                        CatalogEntityTypes.TourImage,
                        image.Id,
                        "es",
                        "altText",
                        "Alt de prueba"
                    )
                );

            db.Set<TourTariff>()
                .Add(
                    new TourTariff(
                        sourceId,
                        1000m,
                        currency.Id,
                        TourTariff.BasePriceSources.Manual,
                        900m
                    )
                );
            var line = new TourAttributeLine(sourceId, attribute.Id, VariantCreationMode.Always, 0);
            db.Set<TourAttributeLine>().Add(line);
            var value = new TourAttributeValue(line.Id, attributeValue.Id, 25m);
            db.Set<TourAttributeValue>().Add(value);
            var variant = new TourVariant(sourceId, [value.Id]);
            db.Set<TourVariant>().Add(variant);
            db.Set<TourVariantValue>()
                .Add(new TourVariantValue(variant.Id, value.Id, attribute.Id));
            db.Set<VariantPriceTier>().Add(new VariantPriceTier(variant.Id, 1, 4, 250m));
            await db.SaveChangesAsync();
        }

        Guid newId;
        await using (var db = fixture.CreateContext())
        {
            var handler = new DuplicateTourCommandHandler(
                db,
                new DuplicateTourCommandValidator(),
                new TourRepository(db),
                BuildDuplicator(db, storage)
            );
            var response = await handler.Handle(
                new DuplicateTourCommand(sourceId, "Completo (copia)", DuplicateTourSections.All),
                default
            );
            newId = response.Id;
        }

        await using var verify = fixture.CreateContext();
        var days = await verify
            .Set<Itinerary>()
            .Where(i => i.TourId == newId)
            .OrderBy(i => i.DayNumber)
            .ToListAsync();
        Assert.Single(days);
        var costs = await verify
            .Set<ItineraryCost>()
            .Where(c => c.ItineraryId == days[0].Id)
            .ToListAsync();
        var cost = Assert.Single(costs);
        Assert.Equal(120m, cost.UnitPrice);

        Assert.Equal(1, await verify.Set<TourCategoryLink>().CountAsync(l => l.TourId == newId));
        Assert.Equal(1, await verify.Set<TourDestinationLink>().CountAsync(l => l.TourId == newId));
        Assert.Equal(1, await verify.Set<TourTagLink>().CountAsync(l => l.TourId == newId));
        Assert.Equal(1, await verify.Set<TourService>().CountAsync(l => l.TourId == newId));
        Assert.Equal(1, await verify.Set<TourRecommendation>().CountAsync(l => l.TourId == newId));

        var images = await verify.Set<TourImage>().Where(i => i.TourId == newId).ToListAsync();
        var imageCopy = Assert.Single(images);
        Assert.True(imageCopy.IsCover);
        Assert.Contains(newId.ToString(), imageCopy.File.Url, StringComparison.Ordinal);
        Assert.DoesNotContain(sourceId.ToString(), imageCopy.File.Url, StringComparison.Ordinal);
        Assert.Single(storage.Uploads);
        var alts = await verify
            .Set<EntityTranslation>()
            .Where(e => e.EntityType == CatalogEntityTypes.TourImage && e.EntityId == imageCopy.Id)
            .ToListAsync();
        Assert.Contains(alts, a => a.Field == "altText" && a.Value == "Alt de prueba");

        var tariff = await verify.Set<TourTariff>().SingleAsync(t => t.TourId == newId);
        Assert.Equal(1000m, tariff.BasePrice);
        var lines = await verify
            .Set<TourAttributeLine>()
            .Where(l => l.TourId == newId)
            .ToListAsync();
        var lineCopy = Assert.Single(lines);
        var values = await verify
            .Set<TourAttributeValue>()
            .Where(v => v.TourAttributeLineId == lineCopy.Id)
            .ToListAsync();
        var valueCopy = Assert.Single(values);
        Assert.Equal(25m, valueCopy.PriceExtra);
        var variants = await verify.Set<TourVariant>().Where(v => v.TourId == newId).ToListAsync();
        var variantCopy = Assert.Single(variants);
        Assert.Equal(TourVariant.BuildSignature([valueCopy.Id]), variantCopy.CombinationSignature);
        var tiers = await verify
            .Set<VariantPriceTier>()
            .Where(t => t.TourVariantId == variantCopy.Id)
            .ToListAsync();
        Assert.Equal(250m, Assert.Single(tiers).PricePerPax);
    }

    private sealed class DuplicateTourStorageFake : IStorageService
    {
        private readonly Dictionary<string, StorageDownloadResult> _blobs = new();

        public List<string> Uploads { get; } = [];

        public void Seed(string key, byte[] data, string contentType) =>
            _blobs[key] = new StorageDownloadResult(
                data,
                new StorageObjectMetadata(Key: key, Size: data.Length, ContentType: contentType)
            );

        public Task<StorageDownloadResult> DownloadFileAsync(
            string key,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(_blobs[key]);

        public Task<StoredFile> UploadForEntityAsync<T>(
            Guid entityId,
            string propertyName,
            StorageFileDto file,
            CancellationToken cancellationToken = default
        )
            where T : IFileStorable
        {
            var path = T.StorageBasePath.Replace(
                "{id}",
                entityId.ToString(),
                StringComparison.Ordinal
            );
            var key = $"{path}/{Guid.NewGuid():N}.jpg";
            Uploads.Add(key);
            return Task.FromResult(
                new StoredFile(
                    $"https://cdn.test/{key}",
                    file.OriginalName ?? file.Filename,
                    file.ContentType,
                    file.Buffer.Length,
                    DateTimeOffset.UtcNow
                )
            );
        }

        public Task<StorageObjectMetadata> UploadFileAsync(
            StorageFileDto file,
            StorageUploadOptions? options = null,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<StorageObjectMetadata> GetFileMetadataAsync(
            string key,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<string> GeneratePresignedUrlAsync(
            string key,
            int expiresInSeconds = 3600,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<bool> DeleteFileAsync(
            string key,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<bool> DeleteIfExistsAsync(
            string? key,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<string> ReplaceFileAsync(
            StorageFileDto file,
            StorageUploadOptions options,
            string? previousKey,
            CancellationToken cancellationToken = default
        ) => throw new NotSupportedException();

        public Task<StoredFile> UploadForEntityAsync<T>(
            T entity,
            string propertyName,
            StorageFileDto file,
            CancellationToken cancellationToken = default
        )
            where T : BaseEntity, IFileStorable => throw new NotSupportedException();

        public Task<StoredFile> ReplaceForEntityAsync<T>(
            T entity,
            string propertyName,
            StorageFileDto file,
            StoredFile? previous,
            CancellationToken cancellationToken = default
        )
            where T : BaseEntity, IFileStorable => throw new NotSupportedException();

        public Task<StoredFile> UploadForEntityAsync<T>(
            Guid entityId,
            Expression<Func<T, object?>> propertySelector,
            StorageFileDto file,
            CancellationToken cancellationToken = default
        )
            where T : IFileStorable => throw new NotSupportedException();

        public Task<StoredFile> UploadForEntityAsync<T>(
            T entity,
            Expression<Func<T, object?>> propertySelector,
            StorageFileDto file,
            CancellationToken cancellationToken = default
        )
            where T : BaseEntity, IFileStorable => throw new NotSupportedException();

        public Task<IReadOnlyList<StoredFile>> UploadManyForEntityAsync<T>(
            Guid entityId,
            Expression<Func<T, object?>> propertySelector,
            IReadOnlyList<StorageFileDto> files,
            int existingCount = 0,
            CancellationToken cancellationToken = default
        )
            where T : IFileStorable => throw new NotSupportedException();

        public Task<bool> DeleteForEntityAsync<T>(
            Expression<Func<T, object?>> propertySelector,
            StoredFile stored,
            CancellationToken cancellationToken = default
        )
            where T : IFileStorable => throw new NotSupportedException();
    }
}
