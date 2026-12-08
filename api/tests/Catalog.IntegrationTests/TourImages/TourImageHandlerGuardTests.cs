using Catalog.Application;
using Catalog.Application.TourImages.Dtos;
using Catalog.Application.TourImages.Queries;
using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using Catalog.Infrastructure.Repositories;
using I18n.Application;
using I18n.Domain.Entities;
using I18n.Domain.Repositories;
using I18n.Domain.Translatable;
using I18n.Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Storage.Domain.ValueObjects;
using TourismHub.Infrastructure.Persistence;
using Xunit;

namespace Catalog.IntegrationTests.TourImages;

/// <summary>
/// Cubre los handlers de las dos consultas de la galería, que TourImageQueryTests no ejercita: ese
/// archivo prueba el repositorio y el composer directamente. Espejo de
/// ItineraryHandlerGuardTests: arma el mismo contenedor mínimo para tener ISender.
/// </summary>
[Collection(nameof(PostgresCollection))]
public sealed class TourImageHandlerGuardTests(PostgresFixture fixture)
{
    private static StoredFile File(string name) =>
        new($"https://cdn.test/tours/x/images/{name}", name, "image/jpeg", 1024);

    private ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();

        services.AddLogging();

        services.AddDbContext<ApplicationDbContext>(o => o.UseNpgsql(fixture.ConnectionString));
        services.AddScoped<DbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ApplicationDbContext>());

        services.AddCatalogApplication();
        services.AddI18nApplication();
        services.AddScoped<ITourImageRepository, TourImageRepository>();
        services.AddScoped<IEntityTranslationRepository, EntityTranslationRepository>();

        return services.BuildServiceProvider();
    }

    private async Task<(Guid TourId, Guid ImageId)> SeedTourWithImageAsync(string? altText = null)
    {
        await using var db = fixture.CreateContext();
        var tour = new Tour(3, 2);
        var image = new TourImage(tour.Id, File("a.jpg"), 0);

        db.Add(tour);
        db.Add(image);
        if (altText is not null)
            db.Add(
                new EntityTranslation(
                    CatalogEntityTypes.TourImage,
                    image.Id,
                    TranslatableRegistry.AdminLocale,
                    "altText",
                    altText
                )
            );
        await db.SaveChangesAsync();

        return (tour.Id, image.Id);
    }

    /// <summary>
    /// Misma guarda de pertenencia que GetItineraryByIdQueryHandler: pedir la imagen de otro tour
    /// por la URL de éste tiene que dar 404. Un typo como
    /// <c>entity.TourId != entity.TourId</c> compilaría, buildearía limpio y sólo esto lo agarra.
    /// </summary>
    [Fact]
    public async Task GetById_a_traves_de_otro_tour_lanza_NotFoundException()
    {
        await fixture.ResetTourImagesAsync();
        var (_, imageId) = await SeedTourWithImageAsync();
        var otherTourId = Guid.NewGuid();

        await using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            sender.Send(new GetTourImageByIdQuery(otherTourId, imageId))
        );
    }

    /// <summary>
    /// Sin esto, el test de arriba pasaría igual aunque el handler siempre tirara NotFoundException:
    /// hace falta un caso feliz que efectivamente devuelva la imagen compuesta.
    /// </summary>
    [Fact]
    public async Task GetById_devuelve_la_imagen_con_su_alt_compuesto()
    {
        await fixture.ResetTourImagesAsync();
        var (tourId, imageId) = await SeedTourWithImageAsync("Playa al atardecer");

        await using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var response = await sender.Send(new GetTourImageByIdQuery(tourId, imageId));

        Assert.Equal(imageId, response.Id);
        Assert.Equal("Playa al atardecer", response.AltText);
    }

    /// <summary>
    /// Fija la decisión deliberada del handler: un tour inexistente no es un 404, es lista vacía
    /// (ver el comentario de GetTourImagesByTourQueryHandler).
    /// </summary>
    [Fact]
    public async Task Un_tour_sin_imagenes_devuelve_lista_vacia()
    {
        await fixture.ResetTourImagesAsync();

        await using var provider = BuildProvider();
        using var scope = provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var response = await sender.Send(new GetTourImagesByTourQuery(Guid.NewGuid()));

        Assert.Empty(response);
    }
}
