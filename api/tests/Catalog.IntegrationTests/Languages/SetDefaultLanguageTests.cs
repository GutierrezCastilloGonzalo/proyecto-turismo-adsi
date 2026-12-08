using Catalog.Application.Languages.Commands;
using Catalog.Domain.Entities;
using Catalog.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Domain.Exceptions;
using TourismHub.Infrastructure.Persistence;
using Xunit;

namespace Catalog.IntegrationTests.Languages;

[Collection(nameof(PostgresCollection))]
public sealed class SetDefaultLanguageTests(PostgresFixture fixture)
{
    private static SetDefaultLanguageCommandHandler CreateHandler(ApplicationDbContext db) =>
        new(db, new SetDefaultLanguageCommandValidator(), new LanguageRepository(db));

    /// <summary>Sembra 'es' como default y 'en' suelto. Devuelve el Id de 'en'.</summary>
    private async Task<Guid> SeedEsDefaultAndEnAsync()
    {
        await fixture.ResetLanguagesAsync();

        await using var db = fixture.CreateContext();
        var en = new Language("en", "English");
        db.Set<Language>().Add(new Language("es", "Español", isDefault: true));
        db.Set<Language>().Add(en);
        await db.SaveChangesAsync();

        return en.Id;
    }

    [Fact]
    public async Task El_swap_deja_exactamente_un_idioma_por_defecto()
    {
        var enId = await SeedEsDefaultAndEnAsync();

        await using (var db = fixture.CreateContext())
            await CreateHandler(db).Handle(new SetDefaultLanguageCommand(enId), default);

        await using var verify = fixture.CreateContext();
        var all = await verify.Set<Language>().ToListAsync();

        Assert.Single(all, x => x.IsDefault);
        Assert.Equal("en", all.Single(x => x.IsDefault).Code);
    }

    [Fact]
    public async Task Pedir_el_default_sobre_el_que_ya_lo_es_no_cambia_nada()
    {
        await fixture.ResetLanguagesAsync();

        Guid esId;
        await using (var db = fixture.CreateContext())
        {
            var es = new Language("es", "Español", isDefault: true);
            db.Set<Language>().Add(es);
            await db.SaveChangesAsync();
            esId = es.Id;
        }

        await using (var db = fixture.CreateContext())
            await CreateHandler(db).Handle(new SetDefaultLanguageCommand(esId), default);

        await using var verify = fixture.CreateContext();
        Assert.Single(await verify.Set<Language>().Where(x => x.IsDefault).ToListAsync());
    }

    [Fact]
    public async Task Un_idioma_archivado_no_puede_tomar_el_default()
    {
        await fixture.ResetLanguagesAsync();

        Guid frId;
        await using (var db = fixture.CreateContext())
        {
            var fr = new Language("fr", "Français");
            fr.Deactivate();
            db.Set<Language>().Add(new Language("es", "Español", isDefault: true));
            db.Set<Language>().Add(fr);
            await db.SaveChangesAsync();
            frId = fr.Id;
        }

        await using (var db = fixture.CreateContext())
        {
            await Assert.ThrowsAsync<DomainException>(() =>
                CreateHandler(db).Handle(new SetDefaultLanguageCommand(frId), default)
            );
        }

        // El default anterior sigue en pie: el rechazo no dejó la tabla sin ninguno.
        await using var verify = fixture.CreateContext();
        var all = await verify.Set<Language>().ToListAsync();

        Assert.Single(all, x => x.IsDefault);
        Assert.Equal("es", all.Single(x => x.IsDefault).Code);
    }
}
