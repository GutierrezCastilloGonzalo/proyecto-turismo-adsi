using System.Data.Common;
using Catalog.Application;
using Catalog.Application.TourRecommendations.Dtos;
using Catalog.Application.TourRecommendations.Queries;
using Catalog.Application.TourServices.Dtos;
using Catalog.Application.TourServices.Queries;
using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using Catalog.Infrastructure.Repositories;
using I18n.Application;
using I18n.Domain.Entities;
using I18n.Domain.Repositories;
using I18n.Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Setup.Application.Common;
using TourismHub.Infrastructure.Persistence;
using Xunit;

namespace Catalog.IntegrationTests.TourLinks;

/// <summary>
/// GET de servicios y recomendaciones del tour, end-to-end pasando por MediatR de verdad: el
/// handler resuelve el nombre enviando GetEntityTranslationsByEntityIdsQuery, igual que en
/// producción. Es la contraparte de TourListingCompositionTests para estos dos vínculos.
/// </summary>
[Collection(nameof(PostgresCollection))]
public sealed class TourLinkCompositionTests(PostgresFixture fixture)
{
    /// <summary>Cuenta los SELECT contra entity_translations para probar que no hay N+1.</summary>
    private sealed class TranslationQueryCounter : DbCommandInterceptor
    {
        public int Count { get; private set; }

        public override InterceptionResult<DbDataReader> ReaderExecuting(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result
        )
        {
            if (
                command.CommandText.Contains(
                    "entity_translations",
                    StringComparison.OrdinalIgnoreCase
                )
            )
                Count++;
            return base.ReaderExecuting(command, eventData, result);
        }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default
        )
        {
            if (
                command.CommandText.Contains(
                    "entity_translations",
                    StringComparison.OrdinalIgnoreCase
                )
            )
                Count++;
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    private ServiceProvider BuildProvider(TranslationQueryCounter counter)
    {
        var services = new ServiceCollection();

        // MediatR resuelve su LicenseAccessor desde el contenedor y necesita logging.
        services.AddLogging();

        services.AddDbContext<ApplicationDbContext>(o =>
            o.UseNpgsql(fixture.ConnectionString).AddInterceptors(counter)
        );
        services.AddScoped<DbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ApplicationDbContext>());

        // Los mismos registros que hace el host, sin lo que no toca este flujo.
        services.AddCatalogApplication();
        services.AddI18nApplication();
        services.AddScoped<ITourServiceRepository, TourServiceRepository>();
        services.AddScoped<ITourRecommendationRepository, TourRecommendationRepository>();
        services.AddScoped<IEntityTranslationRepository, EntityTranslationRepository>();

        return services.BuildServiceProvider();
    }

    /// <summary>Un tour con tres servicios vinculados: dos con nombre en 'es', uno sin ninguno.</summary>
    private async Task<(Guid TourId, Guid Entrada, Guid Guiado, Guid Huerfano)> SeedServicesAsync()
    {
        await fixture.ResetTourLinksAsync();
        await using var db = fixture.CreateContext();

        var tour = new Tour(3, 2);
        var entrada = Service.Create();
        var guiado = Service.Create();
        var huerfano = Service.Create();
        db.Set<Tour>().Add(tour);
        db.Set<Service>().AddRange(entrada, guiado, huerfano);

        db.Set<EntityTranslation>()
            .AddRange(
                new EntityTranslation(
                    CatalogEntityTypes.Service,
                    entrada.Id,
                    "es",
                    "name",
                    "Entrada al parque"
                ),
                new EntityTranslation(
                    CatalogEntityTypes.Service,
                    guiado.Id,
                    "es",
                    "name",
                    "Guiado profesional"
                )
            );

        db.Set<TourService>()
            .AddRange(
                new TourService(tour.Id, entrada.Id, true),
                new TourService(tour.Id, guiado.Id, false),
                new TourService(tour.Id, huerfano.Id, true)
            );

        await db.SaveChangesAsync();

        return (tour.Id, entrada.Id, guiado.Id, huerfano.Id);
    }

    /// <summary>Un tour con tres recomendaciones vinculadas: dos con nombre en 'es', una sin ninguno.</summary>
    private async Task<(
        Guid TourId,
        Guid Bloqueador,
        Guid Calzado,
        Guid Huerfana
    )> SeedRecommendationsAsync()
    {
        await fixture.ResetTourLinksAsync();
        await using var db = fixture.CreateContext();

        var tour = new Tour(3, 2);
        var bloqueador = Recommendation.Create();
        var calzado = Recommendation.Create();
        var huerfana = Recommendation.Create();
        db.Set<Tour>().Add(tour);
        db.Set<Recommendation>().AddRange(bloqueador, calzado, huerfana);

        db.Set<EntityTranslation>()
            .AddRange(
                new EntityTranslation(
                    CatalogEntityTypes.Recommendation,
                    bloqueador.Id,
                    "es",
                    "name",
                    "Bloqueador solar"
                ),
                new EntityTranslation(
                    CatalogEntityTypes.Recommendation,
                    calzado.Id,
                    "es",
                    "name",
                    "Calzado cómodo"
                )
            );

        db.Set<TourRecommendation>()
            .AddRange(
                new TourRecommendation(tour.Id, bloqueador.Id),
                new TourRecommendation(tour.Id, calzado.Id),
                new TourRecommendation(tour.Id, huerfana.Id)
            );

        await db.SaveChangesAsync();

        return (tour.Id, bloqueador.Id, calzado.Id, huerfana.Id);
    }

    private async Task<List<TourServiceResponse>> GetServicesAsync(
        Guid tourId,
        TranslationQueryCounter counter
    )
    {
        await using var provider = BuildProvider(counter);
        using var scope = provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        return await sender.Send(new GetTourServicesQuery(tourId));
    }

    private async Task<List<TourRecommendationResponse>> GetRecommendationsAsync(
        Guid tourId,
        TranslationQueryCounter counter
    )
    {
        await using var provider = BuildProvider(counter);
        using var scope = provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        return await sender.Send(new GetTourRecommendationsQuery(tourId));
    }

    // ---- Servicios ----

    [Fact]
    public async Task Los_servicios_resuelven_nombre_del_locale_admin()
    {
        var (tourId, entrada, guiado, _) = await SeedServicesAsync();

        var items = await GetServicesAsync(tourId, new TranslationQueryCounter());

        Assert.Equal(3, items.Count);
        Assert.Contains(items, x => x.ServiceId == entrada && x.Name == "Entrada al parque");
        Assert.Contains(items, x => x.ServiceId == guiado && x.Name == "Guiado profesional");
    }

    /// <summary>
    /// La afirmación central del spec: una sola query de traducciones para todo el lote de
    /// vínculos del tour, no una por fila. Con tres servicios, un N+1 daría 3 lecturas.
    /// </summary>
    [Fact]
    public async Task Los_servicios_de_un_tour_resuelven_nombres_con_una_sola_query_de_traducciones()
    {
        var (tourId, _, _, _) = await SeedServicesAsync();

        var counter = new TranslationQueryCounter();
        var items = await GetServicesAsync(tourId, counter);

        Assert.Equal(3, items.Count);
        Assert.Equal(1, counter.Count);
    }

    /// <summary>
    /// Un servicio sin fila en i18n viaja con Name null y ordena al final: un null que ordena
    /// antes que todo pondría el dato roto arriba de la lista (spec de ordenamiento §GetTourServices).
    /// </summary>
    [Fact]
    public async Task Un_servicio_sin_traduccion_viaja_con_Name_null_y_ordena_al_final()
    {
        var (tourId, entrada, guiado, huerfano) = await SeedServicesAsync();

        var items = await GetServicesAsync(tourId, new TranslationQueryCounter());

        Assert.Equal([entrada, guiado, huerfano], items.Select(x => x.ServiceId));
        Assert.Null(items.Last().Name);
    }

    [Fact]
    public async Task Un_tour_desconocido_de_servicios_devuelve_lista_vacia()
    {
        await fixture.ResetTourLinksAsync();

        var items = await GetServicesAsync(Guid.NewGuid(), new TranslationQueryCounter());

        Assert.Empty(items);
    }

    // ---- Recomendaciones ----

    [Fact]
    public async Task Las_recomendaciones_resuelven_nombre_del_locale_admin()
    {
        var (tourId, bloqueador, calzado, _) = await SeedRecommendationsAsync();

        var items = await GetRecommendationsAsync(tourId, new TranslationQueryCounter());

        Assert.Equal(3, items.Count);
        Assert.Contains(
            items,
            x => x.RecommendationId == bloqueador && x.Name == "Bloqueador solar"
        );
        Assert.Contains(items, x => x.RecommendationId == calzado && x.Name == "Calzado cómodo");
    }

    /// <summary>
    /// Misma afirmación central que para servicios: una sola query de traducciones para todo el
    /// lote, no una por fila.
    /// </summary>
    [Fact]
    public async Task Las_recomendaciones_de_un_tour_resuelven_nombres_con_una_sola_query_de_traducciones()
    {
        var (tourId, _, _, _) = await SeedRecommendationsAsync();

        var counter = new TranslationQueryCounter();
        var items = await GetRecommendationsAsync(tourId, counter);

        Assert.Equal(3, items.Count);
        Assert.Equal(1, counter.Count);
    }

    [Fact]
    public async Task Una_recomendacion_sin_traduccion_viaja_con_Name_null_y_ordena_al_final()
    {
        var (tourId, bloqueador, calzado, huerfana) = await SeedRecommendationsAsync();

        var items = await GetRecommendationsAsync(tourId, new TranslationQueryCounter());

        Assert.Equal([bloqueador, calzado, huerfana], items.Select(x => x.RecommendationId));
        Assert.Null(items.Last().Name);
    }

    [Fact]
    public async Task Un_tour_desconocido_de_recomendaciones_devuelve_lista_vacia()
    {
        await fixture.ResetTourLinksAsync();

        var items = await GetRecommendationsAsync(Guid.NewGuid(), new TranslationQueryCounter());

        Assert.Empty(items);
    }
}
