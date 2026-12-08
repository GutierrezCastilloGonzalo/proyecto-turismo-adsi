using System.Data.Common;
using Catalog.Application;
using Catalog.Application.Tours.Dtos;
using Catalog.Application.Tours.Queries;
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

namespace Catalog.IntegrationTests.Tours;

/// <summary>
/// Listado end-to-end pasando por MediatR de verdad: el handler resuelve el texto de la página
/// enviando GetEntityTranslationsByEntityIdsQuery, igual que en producción.
/// </summary>
[Collection(nameof(PostgresCollection))]
public sealed class TourListingCompositionTests(PostgresFixture fixture)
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
        services.AddScoped<ITourRepository, TourRepository>();
        services.AddScoped<IEntityTranslationRepository, EntityTranslationRepository>();

        return services.BuildServiceProvider();
    }

    /// <summary>Tres tours: dos con nombre en 'es', uno sin ninguna traducción.</summary>
    private async Task SeedAsync()
    {
        await fixture.ResetToursAsync();
        await using var db = fixture.CreateContext();

        var machu = new Tour(4, 3);
        var cusco = new Tour(2, 1);
        var huerfano = new Tour(1, 0);
        db.Set<Tour>().AddRange(machu, cusco, huerfano);

        db.Set<EntityTranslation>()
            .AddRange(
                new EntityTranslation(
                    CatalogEntityTypes.Tour,
                    machu.Id,
                    "es",
                    "name",
                    "Machu Picchu"
                ),
                new EntityTranslation(
                    CatalogEntityTypes.Tour,
                    machu.Id,
                    "es",
                    "description",
                    "Cuatro días"
                ),
                new EntityTranslation(
                    CatalogEntityTypes.Tour,
                    cusco.Id,
                    "es",
                    "name",
                    "Cusco City"
                ),
                // El inglés no debe aparecer en el listado admin.
                new EntityTranslation(
                    CatalogEntityTypes.Tour,
                    machu.Id,
                    "en",
                    "name",
                    "Machu Picchu Trek"
                )
            );

        await db.SaveChangesAsync();
    }

    private async Task<List<TourResponse>> ListAsync(TranslationQueryCounter counter)
    {
        await using var provider = BuildProvider(counter);
        using var scope = provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();

        var page = await sender.Send(new GetToursQuery { Page = 1, PageSize = 10 });
        return page.Items;
    }

    [Fact]
    public async Task El_listado_resuelve_nombre_y_descripcion_del_locale_admin()
    {
        await SeedAsync();

        var items = await ListAsync(new TranslationQueryCounter());

        Assert.Equal(3, items.Count);

        var machu = items.Single(x => x.Days == 4);
        Assert.Equal("Machu Picchu", machu.Name);
        Assert.Equal("Cuatro días", machu.Description);

        var cusco = items.Single(x => x.Days == 2);
        Assert.Equal("Cusco City", cusco.Name);
        Assert.Null(cusco.Description);
    }

    /// <summary>
    /// Un tour sin traducción viaja con Name null, no con cadena vacía: la distinción entre
    /// "no tiene nombre" y "nunca se cargó" es la señal útil (spec §6).
    /// </summary>
    [Fact]
    public async Task Un_tour_sin_traduccion_viaja_con_Name_null()
    {
        await SeedAsync();

        var items = await ListAsync(new TranslationQueryCounter());

        var huerfano = items.Single(x => x.Days == 1);
        Assert.Null(huerfano.Name);
        Assert.Null(huerfano.Description);
    }

    /// <summary>
    /// La afirmación central de §6: dos queries por página, no una por fila. Con tres tours,
    /// un N+1 daría 3 lecturas de entity_translations.
    /// </summary>
    [Fact]
    public async Task El_listado_resuelve_toda_la_pagina_con_una_sola_query_de_traducciones()
    {
        await SeedAsync();

        var counter = new TranslationQueryCounter();
        var items = await ListAsync(counter);

        Assert.Equal(3, items.Count);
        Assert.Equal(1, counter.Count);
    }

    [Fact]
    public async Task El_listado_admin_no_devuelve_texto_de_locales_de_landing()
    {
        await SeedAsync();

        var items = await ListAsync(new TranslationQueryCounter());

        Assert.DoesNotContain(items, x => x.Name == "Machu Picchu Trek");
    }
}
