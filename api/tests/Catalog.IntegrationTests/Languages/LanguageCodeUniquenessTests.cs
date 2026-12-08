using Catalog.Application.Languages.Commands;
using Catalog.Domain.Entities;
using Catalog.Infrastructure.Repositories;
using Setup.Domain.Exceptions;
using Xunit;

namespace Catalog.IntegrationTests.Languages;

[Collection(nameof(PostgresCollection))]
public sealed class LanguageCodeUniquenessTests(PostgresFixture fixture)
{
    /// <summary>
    /// Éste es el test que protege el desvío contra Currency: ExistsByCodeAsync NO filtra por
    /// IsActive, porque el índice único de Code tampoco lo hace. Si alguien "corrige" el
    /// repositorio para que se parezca a CurrencyRepository, este test pasa de verde a rojo con
    /// un DbUpdateException — que en producción sería un 500 en vez de un 409.
    /// </summary>
    [Fact]
    public async Task Rechaza_un_codigo_que_ya_usa_un_idioma_archivado()
    {
        await fixture.ResetLanguagesAsync();

        await using (var db = fixture.CreateContext())
        {
            var fr = new Language("fr", "Français");
            fr.Deactivate();
            db.Set<Language>().Add(fr);
            await db.SaveChangesAsync();
        }

        await using var ctx = fixture.CreateContext();
        var handler = new CreateLanguageCommandHandler(
            ctx,
            new CreateLanguageCommandValidator(),
            new LanguageRepository(ctx)
        );

        // 'FR' entra en mayúsculas: también prueba que la canonicalización corre antes de comparar.
        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(new CreateLanguageCommand("FR", "Francés"), default)
        );

        Assert.Equal("Ya existe un idioma con el código 'fr'.", ex.Message);
    }
}
